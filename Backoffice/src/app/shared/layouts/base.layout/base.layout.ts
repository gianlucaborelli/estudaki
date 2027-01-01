import { BreakpointObserver } from '@angular/cdk/layout';
import { isPlatformBrowser } from '@angular/common';
import { Component, computed, inject, linkedSignal, PLATFORM_ID, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../../../modules/login/auth.service';
import { MATERIAL_MODULES } from '../../imports/material.imports';

const SMALL_SCREEN = '(max-width: 959.98px)';
const COLLAPSED_KEY = 'backoffice.menu.collapsed';

/**
 * Moldura das telas: barra superior e menu lateral. Em telas grandes o menu fica fixo e pode ser
 * recolhido para só os ícones; em telas pequenas é uma gaveta.
 */
@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet, ...MATERIAL_MODULES],
  selector: 'app-base.layout',
  styleUrl: './base.layout.css',
  templateUrl: './base.layout.html',
})
export class BaseLayout {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly menu = [
    { label: 'Analytics', icon: 'dashboard', link: '/', exact: true },
    { label: 'Provas', icon: 'business', link: '/exams', exact: false },
    { label: 'IA', icon: 'auto_awesome', link: '/ai', exact: false },
  ];

  readonly small = toSignal(
    inject(BreakpointObserver)
      .observe(SMALL_SCREEN)
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );
  /** Aberta ao entrar numa tela grande, fechada ao entrar numa pequena. */
  readonly opened = linkedSignal(() => !this.small());
  private readonly shrunk = signal(
    this.isBrowser && localStorage.getItem(COLLAPSED_KEY) === 'true',
  );
  readonly collapsed = computed(() => this.shrunk() && !this.small());
  readonly expanded = computed(() => this.opened() && !this.collapsed());

  toggleMenu(): void {
    if (this.small()) {
      this.opened.update((opened) => !opened);
      return;
    }
    this.shrunk.update((shrunk) => !shrunk);
    localStorage.setItem(COLLAPSED_KEY, String(this.shrunk()));
  }

  /** Só a gaveta fecha; em telas grandes o menu continua fixo. */
  closeDrawer(): void {
    if (this.small()) {
      this.opened.set(false);
    }
  }

  logout(): void {
    this.authService.logout().subscribe(() => this.router.navigateByUrl('/login'));
  }
}
