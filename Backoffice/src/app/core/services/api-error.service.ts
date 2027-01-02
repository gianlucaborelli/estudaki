import { HttpErrorResponse } from '@angular/common/http';
import { inject, PLATFORM_ID, Service } from '@angular/core';
import { isPlatformServer } from '@angular/common';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ErrorSnackbar } from '../../shared/component/error-snackbar/error-snackbar';

/** Mensagem usada quando a resposta não é um erro da API (rede, proxy). */
export const GENERIC_ERROR_MESSAGE = 'Não foi possível concluir a operação. Tente de novo.';

const NOTICE_DURATION_MS = 8000;

/** Problem Details da API, com o texto já no idioma do usuário em `detail`. */
interface ApiProblem {
  status: number;
  code: string;
  detail: string;
  traceId: string | null;
  errors: Record<string, string>;
}

const REVIEW_ERRORS: Record<string, string> = {
  publish_failed: 'Não foi possível enviar o pedido',
  timeout: 'Tempo esgotado',
  provider_error: 'Erro do provedor de IA',
  invalid_response: 'Resposta inválida da IA',
  prompt_not_found: 'Prompt de revisão não cadastrado',
};

/**
 * Leitor central dos erros da API (princípio IX): a mensagem vem pronta no Problem Details; as telas
 * decidem só pelo `code`.
 */
@Service()
export class ApiErrorService {
  private readonly snackBar = inject(MatSnackBar);
  private readonly isServer = isPlatformServer(inject(PLATFORM_ID));

  /** O aviso de erro interno está aberto: só a pessoa o fecha. */
  private isSupportNoticeOpen = false;
  private waitingNotice: (() => void) | null = null;

  /** Código estável do erro, quando houver. */
  code(error: unknown): string | null {
    return readProblem(error)?.code ?? null;
  }

  message(error: unknown): string {
    const problem = readProblem(error);
    if (!problem) {
      console.error('Resposta sem um erro da API', error);
    }
    return problem?.detail ?? GENERIC_ERROR_MESSAGE;
  }

  /** Mensagem para mostrar na própria tela; num erro interno, com o código para o suporte. */
  inlineMessage(error: unknown): string {
    const traceId = supportCode(readProblem(error));
    const message = this.message(error);
    return traceId ? `${message} Código para o suporte: ${traceId}` : message;
  }

  /** Mensagens por campo de `validation.failed`, com o nome do campo no JSON enviado. */
  fieldErrors(error: unknown): Record<string, string> {
    return readProblem(error)?.errors ?? {};
  }

  /**
   * Avisa que uma ação falhou. As mensagens dos campos que a tela não destaca (`shownFields`) vão
   * junto. A sessão expirada fica de fora: o interceptor já avisa.
   */
  notify(error: unknown, shownFields: readonly string[] = []): void {
    const problem = readProblem(error);
    if (problem?.code === 'auth.required') {
      return;
    }

    const message = this.message(error);
    const traceId = supportCode(problem);
    if (traceId) {
      this.show(() => this.openSupportNotice(message, traceId));
      return;
    }
    const hidden = Object.entries(problem?.errors ?? {})
      .filter(([field]) => !shownFields.includes(field))
      .map(([, text]) => text);
    this.announce([message, ...hidden].join(' '));
  }

  /** Aviso de falha com um texto já pronto. */
  announce(message: string): void {
    this.show(() =>
      this.snackBar.open(message, 'Fechar', {
        duration: NOTICE_DURATION_MS,
        politeness: 'assertive',
      }),
    );
  }

  /** Um aviso novo substitui o anterior, menos o de erro interno: o mais recente espera ele fechar. */
  private show(open: () => void): void {
    if (this.isServer) {
      return;
    }
    if (this.isSupportNoticeOpen) {
      this.waitingNotice = open;
      return;
    }
    open();
  }

  private openSupportNotice(message: string, traceId: string): void {
    this.isSupportNoticeOpen = true;
    this.snackBar
      .openFromComponent(ErrorSnackbar, { data: { message, traceId }, politeness: 'assertive' })
      .afterDismissed()
      .subscribe(() => {
        this.isSupportNoticeOpen = false;
        const next = this.waitingNotice;
        this.waitingNotice = null;
        next?.();
      });
  }

  /** Motivo de falha de uma revisão (campo `error`), em português. */
  reviewErrorLabel(error: string | null | undefined): string {
    if (!error) {
      return '';
    }
    return REVIEW_ERRORS[error] ?? 'Falha na revisão';
  }
}

function readProblem(error: unknown): ApiProblem | null {
  if (!(error instanceof HttpErrorResponse)) {
    return null;
  }
  const body: unknown = error.error;
  if (!body || typeof body !== 'object') {
    return null;
  }
  const { code, detail, traceId, errors } = body as Record<string, unknown>;
  if (typeof code !== 'string' || !code || typeof detail !== 'string' || !detail) {
    return null;
  }
  return {
    status: error.status,
    code,
    detail,
    traceId: typeof traceId === 'string' && traceId ? traceId : null,
    errors: code === 'validation.failed' ? readFields(errors) : {},
  };
}

function readFields(errors: unknown): Record<string, string> {
  if (!errors || typeof errors !== 'object') {
    return {};
  }
  return Object.fromEntries(
    Object.entries(errors)
      .filter(([, messages]) => Array.isArray(messages) && messages.length > 0)
      .map(([field, messages]) => [field, (messages as unknown[]).join(' ')]),
  );
}

/** Só o erro interno (500) precisa do suporte; 502 e 503 passam sozinhos. */
function supportCode(problem: ApiProblem | null): string | null {
  return problem?.status === 500 ? problem.traceId : null;
}
