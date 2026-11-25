import { ChangeDetectionStrategy, Component, OnInit, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { AdminStore } from '../admin.store';
import { AppHeaderComponent } from '../../../shared/components/app-header/app-header.component';

@Component({
  selector: 'app-admin-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, AppHeaderComponent],
  templateUrl: './admin-shell.component.html',
  styleUrl: './admin-shell.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [AdminStore],
})
export class AdminShellComponent implements OnInit {
  readonly store = inject(AdminStore);
  readonly auth = inject(AuthService);

  readonly roleLabel = computed(() => {
    if (this.auth.isNationalAdmin()) return 'National admin';
    if (this.auth.isAdmin()) return 'District admin';
    return 'Officer';
  });

  readonly scopeText = computed(() => {
    if (this.auth.isNationalAdmin()) return 'You see every province and can manage all users.';
    if (this.auth.isAdmin()) return 'You see your district and manage its officers.';
    return 'You see reports for your station.';
  });

  ngOnInit(): void {
    void this.store.load();
  }
}
