export interface AnalyticsDailyCount {
  date: string;
  count: number;
}

export interface AnalyticsVisits {
  uniqueVisitors: number;
  totalSessions: number;
  newVisitors: number;
  returningVisitors: number;
  averageSessionsPerVisitor: number;
  returningVisitorPercentage: number;
  averageViewsPerSession: number;
  visitorsByDay: AnalyticsDailyCount[];
  sessionsByDay: AnalyticsDailyCount[];
  sessionsPerVisitor: { sessionCount: number; visitorCount: number }[];
}

export interface AnalyticsQuestionRanking {
  position: number;
  questionId: string;
  count: number;
  year?: number;
  examCategory?: string;
  examinerOrganization?: string;
  contractingOrganization?: string;
  area?: string;
  answers?: { optionSelected: string; count: number; isCorrect: boolean }[];
  correctCount?: number;
  correctPercentage?: number;
}

export interface AnalyticsQuestions {
  totalViews: number;
  totalAttempts: number;
  distinctViewedQuestions: number;
  distinctAttemptedQuestions: number;
  interactionRate: number;
  viewsByDay: AnalyticsDailyCount[];
  attemptsByDay: AnalyticsDailyCount[];
  topViewed: AnalyticsQuestionRanking[];
  topAttempted: AnalyticsQuestionRanking[];
}
