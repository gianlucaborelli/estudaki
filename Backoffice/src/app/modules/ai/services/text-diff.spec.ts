import { diffLines, DiffLine } from './text-diff';

describe('diffLines', () => {
  const compact = (lines: DiffLine[]) =>
    lines.map((line) => ({ equal: ' ', added: '+', removed: '-' })[line.kind] + line.text);

  it('has only equal lines when the texts are the same, whatever the line break', () => {
    expect(compact(diffLines('a\nb', 'a\r\nb'))).toEqual([' a', ' b']);
    expect(diffLines('', '')).toEqual([]);
  });

  it('shows added, removed and changed lines', () => {
    expect(compact(diffLines('a\nc', 'a\nb\nc'))).toEqual([' a', '+b', ' c']);
    expect(compact(diffLines('a\nb\nc', 'a\nc'))).toEqual([' a', '-b', ' c']);
    expect(compact(diffLines('a\nb\nc', 'a\nx\nc'))).toEqual([' a', '-b', '+x', ' c']);
  });

  it('finds what is common in the middle', () => {
    expect(compact(diffLines('1\na\n2\nb\n3', '1\nx\n2\ny\n3'))).toEqual([
      ' 1',
      '-a',
      '+x',
      ' 2',
      '-b',
      '+y',
      ' 3',
    ]);
  });

  it('accepts an empty side', () => {
    expect(compact(diffLines('', 'a\nb'))).toEqual(['+a', '+b']);
    expect(compact(diffLines('a\nb', ''))).toEqual(['-a', '-b']);
  });

  it('stays fast with many different lines', () => {
    const text = (prefix: string, lines: number) =>
      Array.from({ length: lines }, (_, index) => prefix + index).join('\n');

    let start = performance.now();
    expect(diffLines(text('a', 2000), text('b', 2000))).toHaveLength(4000);
    expect(performance.now() - start).toBeLessThan(500);

    // Longe do comum, mas possível em 50.000 caracteres: não pode travar a tela.
    start = performance.now();
    expect(diffLines('\n'.repeat(24_000) + 'x', text('b', 8000)).length).toBeGreaterThan(8000);
    expect(performance.now() - start).toBeLessThan(500);
  });
});
