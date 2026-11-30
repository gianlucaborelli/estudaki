let sessionInitialization: Promise<void> | undefined;

async function post(path: string, body?: unknown): Promise<void> {
    const response = await fetch(path, {
        method: 'POST',
        credentials: 'include',
        headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
        body: body === undefined ? undefined : JSON.stringify(body)
    });

    if (!response.ok) {
        throw new Error(`Analytics request failed with status ${response.status}`);
    }

    await response.arrayBuffer();
}

export function initializeAnalyticsSession(): Promise<void> {
    sessionInitialization ??= post('/api/analytics/session').catch(() => {
        sessionInitialization = undefined;
    });

    return sessionInitialization;
}

export type QuestionViewContext = 'Search' | 'Direct';

export function trackQuestionView(questionId: string, context: QuestionViewContext): void {
    void initializeAnalyticsSession()
        .then(() =>
            post(`/api/analytics/questions/${encodeURIComponent(questionId)}/views`, { context })
        )
        .catch(() => undefined);
}

export function trackQuestionAttempt(questionId: string, optionSelected: string): void {
    void initializeAnalyticsSession()
        .then(() =>
            post(`/api/analytics/questions/${encodeURIComponent(questionId)}/attempts`, {
                optionSelected
            })
        )
        .catch(() => undefined);
}
