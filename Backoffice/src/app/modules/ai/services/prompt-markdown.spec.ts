import { parsePromptMarkdown } from './prompt-markdown';

describe('parsePromptMarkdown', () => {
  const blocks = (text: string) => parsePromptMarkdown(text).blocks;
  const plain = (text: string) => [{ kind: 'text', text }];

  it('reads headings from level 1 to 6', () => {
    expect(blocks('# Um\n###### Seis')).toEqual([
      { kind: 'heading', level: 1, inlines: plain('Um') },
      { kind: 'heading', level: 6, inlines: plain('Seis') },
    ]);
    expect(blocks('####### Sete')[0].kind).toBe('paragraph');
    expect(blocks('#sem espaço')[0].kind).toBe('paragraph');
  });

  it('reads bullet and numbered lists, with depth and continuation lines', () => {
    expect(blocks('- a\n  - b\n* c\n  segue')).toEqual([
      {
        kind: 'list',
        ordered: false,
        items: [
          { depth: 0, number: null, inlines: plain('a') },
          { depth: 1, number: null, inlines: plain('b') },
          { depth: 0, number: null, inlines: plain('c\nsegue') },
        ],
      },
    ]);
    expect(blocks('3. três\n4. quatro')).toEqual([
      {
        kind: 'list',
        ordered: true,
        items: [
          { depth: 0, number: 3, inlines: plain('três') },
          { depth: 0, number: 4, inlines: plain('quatro') },
        ],
      },
    ]);
  });

  it('reads emphasis and inline code inside a paragraph', () => {
    expect(blocks('Use **negrito**, *itálico* e `a * b`.\nOutra linha')).toEqual([
      {
        kind: 'paragraph',
        inlines: [
          { kind: 'text', text: 'Use ' },
          { kind: 'strong', text: 'negrito' },
          { kind: 'text', text: ', ' },
          { kind: 'em', text: 'itálico' },
          { kind: 'text', text: ' e ' },
          { kind: 'code', text: 'a * b' },
          { kind: 'text', text: '.\nOutra linha' },
        ],
      },
    ]);
    expect(blocks('2 * 3 * 4')).toEqual([{ kind: 'paragraph', inlines: plain('2 * 3 * 4') }]);
  });

  it('keeps fenced code as it is', () => {
    const result = parsePromptMarkdown('```json\n# {"a": 1}\n\n- x\n```\r\ndepois');

    expect(result.blocks).toEqual([
      { kind: 'code', language: 'json', text: '# {"a": 1}\n\n- x' },
      { kind: 'paragraph', inlines: plain('depois') },
    ]);
    expect(result.warnings).toEqual([]);
  });

  it('warns about a code block that is not closed and shows it until the end', () => {
    const result = parsePromptMarkdown('antes\n```\ncódigo\n# ainda código');

    expect(result.blocks[1]).toEqual({
      kind: 'code',
      language: '',
      text: 'código\n# ainda código',
    });
    expect(result.warnings).toEqual(['unclosedCodeBlock']);
  });

  it('treats HTML as text', () => {
    expect(blocks('<img src=x onerror=alert(1)>')).toEqual([
      { kind: 'paragraph', inlines: plain('<img src=x onerror=alert(1)>') },
    ]);
  });

  it('separates paragraphs by blank lines and accepts an empty text', () => {
    expect(blocks('a\n\n\nb')).toHaveLength(2);
    expect(parsePromptMarkdown('')).toEqual({ blocks: [], warnings: [] });
  });
});
