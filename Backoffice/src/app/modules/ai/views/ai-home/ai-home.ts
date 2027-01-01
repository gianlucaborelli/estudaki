import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';

/** Tela "IA": uma aba por assunto. Cada aba tem a própria URL. */
@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet, ...MATERIAL_MODULES],
  selector: 'app-ai-home',
  styleUrl: './ai-home.css',
  templateUrl: './ai-home.html',
})
export class AiHome {
  readonly tabs = [
    { label: 'Prompts', link: '/ai/prompts' },
    { label: 'Uso', link: '/ai/usage' },
  ];
}
