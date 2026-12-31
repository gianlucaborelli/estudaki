export interface MarkdownInline {
  kind: 'text' | 'strong' | 'em' | 'code';
  text: string;
}

export interface MarkdownListItem {
  /** Nível de recuo, a partir de 0. */
  depth: number;
  /** Número escrito no texto, nas listas numeradas. */
  number: number | null;
  inlines: MarkdownInline[];
}

export type MarkdownBlock =
  | { kind: 'heading'; level: number; inlines: MarkdownInline[] }
  | { kind: 'paragraph'; inlines: MarkdownInline[] }
  | { kind: 'list'; ordered: boolean; items: MarkdownListItem[] }
  | { kind: 'code'; language: string; text: string };

export type MarkdownWarning = 'unclosedCodeBlock';

export interface ParsedMarkdown {
  blocks: MarkdownBlock[];
  warnings: MarkdownWarning[];
}

const FENCE = /^\s{0,3}```\s*([^`]*)$/;
const HEADING = /^(#{1,6})\s+(.+)$/;
const LIST_ITEM = /^(\s*)(?:[-*]|(\d{1,9})\.)\s+(.*)$/;
const INLINE = /`([^`]+)`|\*\*(\S(?:[^*]*[^\s*])?)\*\*|\*(\S(?:[^*]*[^\s*])?)\*/g;

/**
 * Lê o Markdown usado nos prompts: títulos, listas, ênfases e código. Só para leitura na tela;
 * a IA recebe o texto puro. O resultado são dados, renderizados por template: HTML no texto
 * continua sendo texto.
 */
export function parsePromptMarkdown(text: string): ParsedMarkdown {
  const lines = text.split(/\r\n|\r|\n/);
  const blocks: MarkdownBlock[] = [];
  const warnings: MarkdownWarning[] = [];
  let paragraph: string[] = [];
  let list: {
    ordered: boolean;
    items: { depth: number; number: number | null; text: string }[];
  } | null = null;

  const flush = () => {
    if (paragraph.length > 0) {
      blocks.push({ kind: 'paragraph', inlines: parseInlines(paragraph.join('\n')) });
      paragraph = [];
    }
    if (list) {
      blocks.push({
        kind: 'list',
        ordered: list.ordered,
        items: list.items.map(({ depth, number, text: item }) => ({
          depth,
          number,
          inlines: parseInlines(item),
        })),
      });
      list = null;
    }
  };

  for (let index = 0; index < lines.length; index++) {
    const line = lines[index];

    const fence = FENCE.exec(line);
    if (fence) {
      flush();
      const code: string[] = [];
      index++;
      while (index < lines.length && !/^\s{0,3}```\s*$/.test(lines[index])) {
        code.push(lines[index++]);
      }
      if (index >= lines.length) {
        warnings.push('unclosedCodeBlock');
      }
      blocks.push({ kind: 'code', language: fence[1].trim(), text: code.join('\n') });
      continue;
    }

    if (line.trim() === '') {
      flush();
      continue;
    }

    const heading = HEADING.exec(line);
    if (heading) {
      flush();
      blocks.push({
        kind: 'heading',
        level: heading[1].length,
        inlines: parseInlines(heading[2].trim()),
      });
      continue;
    }

    const item = LIST_ITEM.exec(line);
    if (item) {
      const depth = Math.floor(item[1].replace(/\t/g, '  ').length / 2);
      const number = item[2] === undefined ? null : Number(item[2]);
      // Um item recuado continua a lista de cima, mesmo com outro marcador.
      if (!list || (depth === 0 && list.ordered !== (number !== null))) {
        flush();
        list = { ordered: number !== null, items: [] };
      }
      list.items.push({ depth, number, text: item[3] });
      continue;
    }

    if (list && /^\s/.test(line)) {
      list.items[list.items.length - 1].text += `\n${line.trim()}`;
      continue;
    }

    if (list) {
      flush();
    }
    paragraph.push(line);
  }

  flush();
  return { blocks, warnings };
}

function parseInlines(text: string): MarkdownInline[] {
  const inlines: MarkdownInline[] = [];
  let end = 0;
  for (const match of text.matchAll(INLINE)) {
    if (match.index > end) {
      inlines.push({ kind: 'text', text: text.slice(end, match.index) });
    }
    if (match[1] !== undefined) {
      inlines.push({ kind: 'code', text: match[1] });
    } else if (match[2] !== undefined) {
      inlines.push({ kind: 'strong', text: match[2] });
    } else {
      inlines.push({ kind: 'em', text: match[3] });
    }
    end = match.index + match[0].length;
  }
  if (end < text.length) {
    inlines.push({ kind: 'text', text: text.slice(end) });
  }
  return inlines;
}
