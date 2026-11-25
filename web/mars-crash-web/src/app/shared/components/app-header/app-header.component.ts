import { ChangeDetectionStrategy, Component, ElementRef, HostListener, computed, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './app-header.component.html',
  styleUrl: './app-header.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppHeaderComponent {
  readonly auth = inject(AuthService);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly menuOpen = signal(false);

  readonly name = computed(() => {
    const u = this.auth.user();
    return u ? `${u.firstName} ${u.lastName}`.trim() : '';
  });
  readonly initial = computed(() => this.name().charAt(0).toUpperCase() || '?');
  readonly maskedId = computed(() => {
    const id = this.auth.user()?.idNumber ?? '';
    return id ? '••••••' + id.slice(-4) : '';
  });
  readonly roleLabel = computed(() => {
    if (this.auth.isNationalAdmin()) return 'National admin';
    if (this.auth.isAdmin()) return 'District admin';
    if (this.auth.isOfficerOrAdmin()) return 'Officer';
    return null;
  });

  toggleMenu(): void {
    this.menuOpen.update(open => !open);
  }

  closeMenu(): void {
    this.menuOpen.set(false);
  }

  signOut(): void {
    this.closeMenu();
    this.auth.logout();
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(e: MouseEvent): void {
    if (this.menuOpen() && !this.host.nativeElement.contains(e.target as Node)) this.closeMenu();
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.closeMenu();
  }
}
