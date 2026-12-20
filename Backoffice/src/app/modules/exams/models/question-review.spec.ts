import { describeLookalike } from './question-review';

describe('describeLookalike', () => {
  it.each([
    ['curly-double-quote>straight-double-quote', 'aspas curvas → aspas retas'],
    ['en-dash>hyphen', 'meia-risca (–) → hífen (-)'],
    ['nbsp>space', 'espaço que não quebra linha → espaço'],
    ['double-space>space', 'espaço duplo → espaço'],
    ['curly-double-quote+space>straight-double-quote', 'aspas curvas e espaço → aspas retas'],
    ['line-break>', 'quebra de linha → nada'],
    ['unicode-normalization', 'mesmo caractere, codificado de outro jeito'],
    ['unknown>space', 'unknown → espaço'],
  ])('describes %s', (code, text) => {
    expect(describeLookalike(code)).toBe(text);
  });
});
