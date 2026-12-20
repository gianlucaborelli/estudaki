import { Routes } from '@angular/router';
import { SignInComponent } from './modules/login/view/sign-in.component/sign-in.component';
import { BaseLayout } from './shared/layouts/base.layout/base.layout';
import { Home } from './modules/home/views/home/home';
import { authGuard, backofficeGuard, guestGuard } from './core/guards/auth.guard';
import { AnalyticsDashboard } from './modules/analytics/views/analytics-dashboard/analytics-dashboard';
import { ExamList } from './modules/exams/views/exam-list/exam-list';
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
    ]
  }
];
