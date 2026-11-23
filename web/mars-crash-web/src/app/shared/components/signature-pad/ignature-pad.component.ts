import { AfterViewInit, ChangeDetectionStrategy, Component, ElementRef, booleanAttribute, input, output, signal, viewChild } from '@angular/core';

const PAD_W = 600;
const PAD_H = 170;

/** CR1 "Signature" box: draw with mouse, pen or finger; export as PNG. */
@Component({
  selector: 'app-signature-pad',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="pad" [class.disabled]="disabled()">
      <canvas
        #canvas
        [width]="w"
        [height]="h"
        [attr.aria-label]="label()"
        (pointerdown)="start($event)"
        (pointermove)="move($event)"
        (pointerup)="end()"
        (pointercancel)="end()">
      </canvas>
      @if (!hasInk()) {
        <span class="placeholder">{{ placeholder() }}</span>
      }
      @if (hasInk() && !disabled()) {
        <button type="button" class="clear" (click)="clear()">Clear</button>
      }
    </div>
  `,
  styleUrl: './signature-pad.component.scss',
})
export class SignaturePadComponent implements AfterViewInit {
  readonly label = input('Signature');
  readonly placeholder = input('Sign here');
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly changed = output<boolean>();

  protected readonly w = PAD_W;
  protected readonly h = PAD_H;
  readonly hasInk = signal(false);

  private readonly canvasRef = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
  private ctx?: CanvasRenderingContext2D | null;
  private drawing = false;

  ngAfterViewInit(): void {
    this.ctx = this.canvasRef().nativeElement.getContext('2d');
    if (!this.ctx) return;
    this.ctx.lineWidth = 2.4;
    this.ctx.lineCap = 'round';
    this.ctx.lineJoin = 'round';
    this.ctx.strokeStyle = '#1c2619';
    this.paintBackground();
  }

  /** PNG of the signature, or null when nothing was drawn. */
  toBlob(): Promise<Blob | null> {
    if (!this.hasInk()) return Promise.resolve(null);
    return new Promise(res => this.canvasRef().nativeElement.toBlob(res, 'image/png'));
  }

  clear(): void {
    this.paintBackground();
    this.hasInk.set(false);
    this.changed.emit(false);
  }

  protected start(e: PointerEvent): void {
    if (this.disabled() || !this.ctx) return;
    this.canvasRef().nativeElement.setPointerCapture(e.pointerId);
    this.drawing = true;
    const { x, y } = this.point(e);
    this.ctx.beginPath();
    this.ctx.moveTo(x, y);
  }

  protected move(e: PointerEvent): void {
    if (!this.drawing || !this.ctx) return;
    const { x, y } = this.point(e);
    this.ctx.lineTo(x, y);
    this.ctx.stroke();
    if (!this.hasInk()) {
      this.hasInk.set(true);
      this.changed.emit(true);
    }
  }

  protected end(): void {
    this.drawing = false;
  }

  private point(e: PointerEvent): { x: number; y: number } {
    const c = this.canvasRef().nativeElement;
    const r = c.getBoundingClientRect();
    return { x: ((e.clientX - r.left) * c.width) / r.width, y: ((e.clientY - r.top) * c.height) / r.height };
  }

  private paintBackground(): void {
    if (!this.ctx) return;
    this.ctx.save();
    this.ctx.fillStyle = '#ffffff';
    this.ctx.fillRect(0, 0, PAD_W, PAD_H);
    this.ctx.restore();
  }
}