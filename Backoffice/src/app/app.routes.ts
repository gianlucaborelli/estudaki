import { Routes } from '@angular/router';
import { SignInComponent } from './modules/login/view/sign-in.component/sign-in.component';
import { BaseLayout } from './shared/layouts/base.layout/base.layout';
import { Home } from './modules/home/views/home/home';
import { authGuard, backofficeGuard, guestGuard } from './core/guards/auth.guard';
import { AnalyticsDashboard } from './modules/analytics/views/analytics-dashboard/analytics-dashboard';
import { ExamList } from './modules/exams/views/exam-list/exam-list';
import { unsavedChangesGuard } from './modules/ai/views/ai-prompt-editor/unsaved-changes.guard';
import { ExamDetails } from './modules/exams/views/exam-details/exam-details';

export const routes: Routes = [
  {
    path: 'login',
    component: SignInComponent,
    canActivate: [guestGuard]
  },
  {
    path: '',
    component: BaseLayout,
    canActivate: [authGuard],
    children: [
      {
        path: '',
        component: AnalyticsDashboard,
        pathMatch: 'full'
      },
      {
        path: 'home',
        component: Home,
        pathMatch: 'full'
      },
      {
        path: 'exams',
        component: ExamList,
        pathMatch: 'full'
      },
      {
        path: 'exams/:id',
        component: ExamDetails
      },
      {
        path: 'backoffice/analytics',
        component: AnalyticsDashboard,
        canActivate: [backofficeGuard]
      },
      {
        path: 'ai/usage',
        loadComponent: () => import('./modules/ai/views/ai-usage/ai-usage').then((m) => m.AiUsage),
        canActivate: [backofficeGuard]
      },
      {
        path: 'ai/prompts',
        loadComponent: () =>
          import('./modules/ai/views/ai-prompt-list/ai-prompt-list').then((m) => m.AiPromptList),
        canActivate: [backofficeGuard],
        pathMatch: 'full'
      },
      {
        path: 'ai/prompts/:name',
        loadComponent: () =>
          import('./modules/ai/views/ai-prompt-detail/ai-prompt-detail').then((m) => m.AiPromptDetail),
        canActivate: [backofficeGuard]
      },
      {
        path: 'ai/prompts/:name/edit',
        loadComponent: () =>
          import('./modules/ai/views/ai-prompt-editor/ai-prompt-editor').then((m) => m.AiPromptEditor),
        canActivate: [backofficeGuard],
        canDeactivate: [unsavedChangesGuard]
      },
      {
        path: 'ai/prompts/:name/complements/new',
        loadComponent: () =>
          import('./modules/ai/views/ai-prompt-editor/ai-prompt-editor').then((m) => m.AiPromptEditor),
        canActivate: [backofficeGuard],
        canDeactivate: [unsavedChangesGuard],
        data: { newComplement: true }
      },
    ]
  }
];
