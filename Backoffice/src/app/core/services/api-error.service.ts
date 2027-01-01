import { HttpErrorResponse } from '@angular/common/http';
import { Service } from '@angular/core';

/** Mensagem usada quando o erro da API não tem tradução conhecida. */
export const GENERIC_ERROR_MESSAGE = 'Não foi possível concluir a operação. Tente de novo.';

const MESSAGES: Record<string, string> = {
  'question_review.already_in_progress': 'Esta questão já tem uma revisão em andamento.',
  'question_review.item_outdated':
    'A questão mudou desde a revisão; este item não pode mais ser aplicado. Você pode recusá-lo.',
  'question_review.item_already_decided': 'Este item já foi decidido por outra pessoa.',
  'question_review.invalid_classification':
    'A classificação ficaria inválida: a área ou alguma subárea está vazia ou passa de 120 caracteres.',
  'question_review.not_awaiting_decision': 'Esta revisão não está aguardando decisão.',
  'question_review.changes_mismatch':
    'As mudanças deste item mudaram. Recarregue a revisão e decida de novo.',
  'question_review.not_found': 'Revisão ou item não encontrado.',
  'question_review.item_not_found': 'Revisão ou item não encontrado.',
  'question_review.record_unavailable':
    'Não foi possível carregar o resultado da revisão. Tente de novo.',
  'question_unification.question_missing':
    'Alguma questão do grupo não existe mais. Nada foi alterado; refaça a análise.',
  'question_unification.not_in_public_notice':
    'Alguma questão não pertence mais a este edital. Nada foi alterado.',
  'question_unification.same_exam':
    'O grupo tem questões diferentes da mesma prova. Nada foi alterado.',
  'question_unification.content_changed':
    'O texto de alguma questão mudou. Nada foi alterado; confira o grupo de novo.',
  'question_unification.published_not_confirmed':
    'Há questões publicadas no grupo. Confirme a exclusão delas.',
  'question_unification.outdated':
    'A questão mudou durante a operação. Nada foi alterado; refaça a análise.',
  'question_unification.incomplete':
    'A unificação não terminou: alguma cópia não foi excluída. Tente de novo.',
  'exam.not_found': 'A prova não existe mais ou a questão não está nela.',
  'question.not_found': 'A questão não existe mais.',
  'public_notice.not_found': 'Edital não encontrado.',
  'ai_usage.invalid_period': 'Período inválido. Escolha até um ano.',
  'ai_prompt.not_found': 'Prompt não encontrado.',
  'ai_prompt.version_not_found': 'Esta versão não está no histórico do prompt.',
  'ai_prompt.read_only': 'Este prompt não é mais usado pelo sistema e não pode ser alterado.',
  'ai_prompt.already_current': 'Esta já é a versão em uso.',
  'ai_prompt.conflict':
    'O prompt foi alterado por outra pessoa depois que você começou. Recarregue a versão nova; o seu texto continua no editor.',
  'ai_prompt_complement.title_taken': 'Já existe um complemento com este título nesta categoria.',
  'ai_prompt_complement.already_used':
    'Este complemento já foi usado em consultas de IA e não pode ser apagado. Você pode desativá-lo.',
  'ai_prompt_complement.order_conflict':
    'A lista de complementos mudou. Confira a ordem atual e tente de novo.',
};

/** Erros de `validation.failed` com tradução, pela mensagem fixa da API. */
const VALIDATION_MESSAGES: Record<string, string> = {
  'Prompt content is required.': 'O texto do prompt não pode ficar vazio.',
  'Prompt content must be at most 50000 characters long.':
    'O texto passa do limite de 50.000 caracteres.',
  'Prompt description must be at most 500 characters long.':
    'A descrição passa do limite de 500 caracteres.',
  'Complement title is required.': 'O título do complemento não pode ficar vazio.',
  'Complement title must be at most 100 characters long.':
    'O título passa do limite de 100 caracteres.',
  'Exam category is invalid.': 'Escolha uma categoria de prova válida.',
};

const REVIEW_ERRORS: Record<string, string> = {
  publish_failed: 'Não foi possível enviar o pedido',
  timeout: 'Tempo esgotado',
  provider_error: 'Erro do provedor de IA',
  invalid_response: 'Resposta inválida da IA',
  prompt_not_found: 'Prompt de revisão não cadastrado',
};

/**
 * Tradutor central de erros da API (princípio IX): lê o `code` do Problem Details e devolve
 * a mensagem em português. Erros sem tradução caem na mensagem genérica.
 */
@Service()
export class ApiErrorService {
  /** Código estável do erro (`code` do Problem Details), quando houver. */
  code(error: unknown): string | null {
    const body = error instanceof HttpErrorResponse ? error.error : undefined;
    const code = body && typeof body === 'object' ? (body as { code?: unknown }).code : undefined;
    return typeof code === 'string' ? code : null;
  }

  message(error: unknown): string {
    const code = this.code(error);
    if (code && MESSAGES[code]) {
      return MESSAGES[code];
    }
    const validation = code === 'validation.failed' ? this.validationMessage(error) : null;
    if (validation) {
      return validation;
    }
    console.error('Erro da API sem tradução', error);
    return GENERIC_ERROR_MESSAGE;
  }

  private validationMessage(error: unknown): string | null {
    const errors: unknown = (error as HttpErrorResponse).error?.errors;
    if (!errors || typeof errors !== 'object') {
      return null;
    }
    const known = Object.values(errors)
      .flat()
      .map((message) => VALIDATION_MESSAGES[String(message)])
      .filter(Boolean);
    return known.length > 0 ? known.join(' ') : null;
  }

  /** Motivo de falha de uma revisão (campo `error`), em português. */
  reviewErrorLabel(error: string | null | undefined): string {
    if (!error) {
      return '';
    }
    return REVIEW_ERRORS[error] ?? 'Falha na revisão';
  }
}
