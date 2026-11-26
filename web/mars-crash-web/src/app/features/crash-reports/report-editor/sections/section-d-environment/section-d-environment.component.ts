import { AfterViewInit, ChangeDetectionStrategy, Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { CrBoxesComponent } from '@shared/components/cr-boxes/cr-boxes.component';
import { DialogService } from '@core/ui/dialog.service';
import { SectionDEnvironmentFacade } from './section-d-environment.facade';
import { FormIssuesComponent } from '@shared/components/form-issues/form-issues.component';

const SKETCH_W = 1200;
const SKETCH_H = 460;
const UNDO_LIMIT = 25;

@Component({
  selector: 'app-section-d-environment',
  imports: [FormIssuesComponent, CrBoxesComponent, NgTemplateOutlet],
  providers: [SectionDEnvironmentFacade],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './section-d-environment.component.html',
  styleUrl: './section-d-environment.component.scss',
})
export class SectionDEnvironmentComponent implements AfterViewInit {
  protected readonly facade = inject(SectionDEnvironmentFacade);
  private readonly dialog = inject(DialogService);
  readonly canvasRef = viewChild.required<ElementRef<HTMLCanvasElement>>('sketchCanvas');

  protected readonly sketchW = SKETCH_W;
  protected readonly sketchH = SKETCH_H;
  protected readonly canUndo = signal(false);

  private ctx?: CanvasRenderingContext2D | null;
  private drawing = false;
  private history: ImageData[] = [];

  ngAfterViewInit(): void {
    this.ctx = this.canvasRef().nativeElement.getContext('2d');
    if (!this.ctx) return;
    this.ctx.lineWidth = 2.5;
    this.ctx.lineCap = 'round';
    this.ctx.lineJoin = 'round';
    this.ctx.strokeStyle = '#1c2619';
    this.paintBackground();
  }

  startDraw(e: PointerEvent): void {
    if (!this.ctx) return;
    const canvas = this.canvasRef().nativeElement;
    canvas.setPointerCapture(e.pointerId);
    this.pushHistory();
    this.drawing = true;
    const { x, y } = this.toCanvas(e);
    this.ctx.beginPath();
    this.ctx.moveTo(x, y);
  }

  moveDraw(e: PointerEvent): void {
    if (!this.drawing || !this.ctx) return;
    const { x, y } = this.toCanvas(e);
    this.ctx.lineTo(x, y);
    this.ctx.stroke();
    if (!this.facade.hasSketchDrawn()) {
      this.facade.hasSketchDrawn.set(true);
      this.facade.store.markDirty('D');
    }
  }

  stopDraw(): void {
    this.drawing = false;
  }

  undo(): void {
    const prev = this.history.pop();
    if (prev && this.ctx) this.ctx.putImageData(prev, 0, 0);
    this.canUndo.set(this.history.length > 0);
    if (this.history.length === 0) this.facade.hasSketchDrawn.set(false);
  }

  async clearSketch(): Promise<void> {
    if (!this.ctx) return;
    if (this.facade.hasSketchDrawn()) {
      const ok = await this.dialog.confirm({
        kind: 'warning',
        title: 'Clear the accident sketch?',
        text: 'Everything drawn on the canvas will be erased. You can still use Undo straight afterwards.',
        confirmText: 'Clear sketch',
      });
      if (!ok) return;
    }
    this.pushHistory();
    this.paintBackground();
    this.facade.hasSketchDrawn.set(false);
  }

  /** Pointer → canvas pixels, independent of the CSS size the canvas is rendered at. */
  private toCanvas(e: PointerEvent): { x: number; y: number } {
    const canvas = this.canvasRef().nativeElement;
    const rect = canvas.getBoundingClientRect();
    return {
      x: ((e.clientX - rect.left) * canvas.width) / rect.width,
      y: ((e.clientY - rect.top) * canvas.height) / rect.height,
    };
  }

  private pushHistory(): void {
    if (!this.ctx) return;
    this.history.push(this.ctx.getImageData(0, 0, SKETCH_W, SKETCH_H));
    if (this.history.length > UNDO_LIMIT) this.history.shift();
    this.canUndo.set(true);
  }

  /** White fill so the exported PNG isn't transparent. */
  private paintBackground(): void {
    if (!this.ctx) return;
    this.ctx.save();
    this.ctx.fillStyle = '#ffffff';
    this.ctx.fillRect(0, 0, SKETCH_W, SKETCH_H);
    this.ctx.restore();
  }
}