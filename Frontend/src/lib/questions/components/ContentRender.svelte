<script lang="ts">
	import 'katex/dist/katex.min.css';

	type Props = {
		content: string;
	};

	let { content }: Props = $props();
</script>

<div class="question-content">
	<!-- eslint-disable-next-line svelte/no-at-html-tags -->
	{@html content}
</div>

<style>
	/* Classes geradas pelo editor Quill usado ao cadastrar as questões.
	   Sem essas regras, atributos como alinhamento, tamanho de fonte,
	   recuo e direção de texto ficam sem efeito ao renderizar o conteúdo. */
	.question-content :global(.ql-align-center) {
		text-align: center;
	}

	.question-content :global(.ql-align-right) {
		text-align: right;
	}

	.question-content :global(.ql-align-justify) {
		text-align: justify;
	}

	.question-content :global(.ql-align-center img),
	.question-content :global(.ql-align-center video),
	.question-content :global(.ql-align-center iframe) {
		margin-right: auto;
		margin-left: auto;
	}

	.question-content :global(.ql-align-right img),
	.question-content :global(.ql-align-right video),
	.question-content :global(.ql-align-right iframe) {
		margin-right: 0;
		margin-left: auto;
	}

	.question-content :global(.ql-size-small) {
		font-size: 0.75em;
	}

	.question-content :global(.ql-size-large) {
		font-size: 1.5em;
	}

	.question-content :global(.ql-size-huge) {
		font-size: 2.5em;
	}

	.question-content :global(.ql-font-serif) {
		font-family: Georgia, 'Times New Roman', serif;
	}

	.question-content :global(.ql-font-monospace) {
		font-family: Monaco, 'Courier New', monospace;
	}

	.question-content :global(.ql-direction-rtl) {
		direction: rtl;
		text-align: inherit;
	}

	.question-content :global(.ql-indent-1) {
		padding-left: 3em;
	}

	.question-content :global(.ql-indent-2) {
		padding-left: 6em;
	}

	.question-content :global(.ql-indent-3) {
		padding-left: 9em;
	}

	.question-content :global(.ql-indent-4) {
		padding-left: 12em;
	}

	.question-content :global(.ql-indent-5) {
		padding-left: 15em;
	}

	.question-content :global(.ql-indent-6) {
		padding-left: 18em;
	}

	.question-content :global(.ql-indent-7) {
		padding-left: 21em;
	}

	.question-content :global(.ql-indent-8) {
		padding-left: 24em;
	}

	.question-content :global(.ql-formula) {
		padding: 0 0.15rem;
	}

	.question-content :global(.katex) {
		font-size: 1em !important;
	}

	/* Formatações de bloco do Quill 2, espelhando quill.core.css e quill.snow.css
	   (o que o administrador vê no editor do Backoffice). O reset do Tailwind
	   remove tamanhos de título, marcadores de lista, bordas e espaços.
	   Os contadores das listas são reiniciados com counter-set (não counter-reset),
	   como no Quill: counter-reset em um bloco abriria um novo escopo e a
	   numeração da lista seguinte não recomeçaria. */
	.question-content {
		counter-reset: list-0 list-1 list-2 list-3 list-4 list-5 list-6 list-7 list-8 list-9;
		tab-size: 4;
	}

	.question-content :global {
		p,
		li,
		h1,
		h2,
		h3,
		h4,
		h5,
		h6,
		blockquote,
		td {
			white-space: pre-wrap;
		}

		p,
		h1,
		h2,
		h3,
		h4,
		h5,
		h6 {
			counter-set: list-0 list-1 list-2 list-3 list-4 list-5 list-6 list-7 list-8 list-9;
		}

		h1,
		h2,
		h3,
		h4,
		h5,
		h6 {
			font-weight: 700;
		}

		h1 {
			font-size: 2em;
		}

		h2 {
			font-size: 1.5em;
		}

		h3 {
			font-size: 1.17em;
		}

		h4 {
			font-size: 1em;
		}

		h5 {
			font-size: 0.83em;
		}

		h6 {
			font-size: 0.67em;
		}

		/* Listas: o Quill 2 grava todos os tipos como <ol><li data-list="...">
		   com um <span class="ql-ui"> que recebe o marcador. */
		ol,
		ul {
			padding-left: 1.5em;
		}

		ul > li:not([data-list]) {
			list-style-type: disc;
		}

		ol > li:not([data-list]) {
			list-style-type: decimal;
		}

		li[data-list] {
			counter-set: list-1 list-2 list-3 list-4 list-5 list-6 list-7 list-8 list-9;
			list-style-type: none;
			padding-left: 1.5em;
			position: relative;
		}

		li[data-list] > .ql-ui::before {
			display: inline-block;
			margin-left: -1.5em;
			margin-right: 0.3em;
			text-align: right;
			white-space: nowrap;
			width: 1.2em;
		}

		li[data-list='bullet'] > .ql-ui::before {
			content: '\2022';
		}

		li[data-list='checked'] > .ql-ui,
		li[data-list='unchecked'] > .ql-ui {
			color: var(--text-muted);
		}

		li[data-list='checked'] > .ql-ui::before {
			content: '\2611';
		}

		li[data-list='unchecked'] > .ql-ui::before {
			content: '\2610';
		}

		li[data-list='ordered'] {
			counter-increment: list-0;
		}

		li[data-list='ordered'] > .ql-ui::before {
			content: counter(list-0, decimal) '. ';
		}

		li[data-list='ordered'].ql-indent-1 {
			counter-increment: list-1;
		}

		li[data-list='ordered'].ql-indent-1 > .ql-ui::before {
			content: counter(list-1, lower-alpha) '. ';
		}

		li[data-list].ql-indent-1 {
			counter-set: list-2 list-3 list-4 list-5 list-6 list-7 list-8 list-9;
			padding-left: 4.5em;
		}
		li[data-list='ordered'].ql-indent-2 {
			counter-increment: list-2;
		}

		li[data-list='ordered'].ql-indent-2 > .ql-ui::before {
			content: counter(list-2, lower-roman) '. ';
		}

		li[data-list].ql-indent-2 {
			counter-set: list-3 list-4 list-5 list-6 list-7 list-8 list-9;
			padding-left: 7.5em;
		}
		li[data-list='ordered'].ql-indent-3 {
			counter-increment: list-3;
		}

		li[data-list='ordered'].ql-indent-3 > .ql-ui::before {
			content: counter(list-3, decimal) '. ';
		}

		li[data-list].ql-indent-3 {
			counter-set: list-4 list-5 list-6 list-7 list-8 list-9;
			padding-left: 10.5em;
		}
		li[data-list='ordered'].ql-indent-4 {
			counter-increment: list-4;
		}

		li[data-list='ordered'].ql-indent-4 > .ql-ui::before {
			content: counter(list-4, lower-alpha) '. ';
		}

		li[data-list].ql-indent-4 {
			counter-set: list-5 list-6 list-7 list-8 list-9;
			padding-left: 13.5em;
		}
		li[data-list='ordered'].ql-indent-5 {
			counter-increment: list-5;
		}

		li[data-list='ordered'].ql-indent-5 > .ql-ui::before {
			content: counter(list-5, lower-roman) '. ';
		}

		li[data-list].ql-indent-5 {
			counter-set: list-6 list-7 list-8 list-9;
			padding-left: 16.5em;
		}
		li[data-list='ordered'].ql-indent-6 {
			counter-increment: list-6;
		}

		li[data-list='ordered'].ql-indent-6 > .ql-ui::before {
			content: counter(list-6, decimal) '. ';
		}

		li[data-list].ql-indent-6 {
			counter-set: list-7 list-8 list-9;
			padding-left: 19.5em;
		}
		li[data-list='ordered'].ql-indent-7 {
			counter-increment: list-7;
		}

		li[data-list='ordered'].ql-indent-7 > .ql-ui::before {
			content: counter(list-7, lower-alpha) '. ';
		}

		li[data-list].ql-indent-7 {
			counter-set: list-8 list-9;
			padding-left: 22.5em;
		}
		li[data-list='ordered'].ql-indent-8 {
			counter-increment: list-8;
		}

		li[data-list='ordered'].ql-indent-8 > .ql-ui::before {
			content: counter(list-8, lower-roman) '. ';
		}

		li[data-list].ql-indent-8 {
			counter-set: list-9;
			padding-left: 25.5em;
		}

		blockquote {
			border-left: 4px solid var(--border);
			margin: 5px 0;
			padding-left: 16px;
		}

		code {
			background-color: var(--surface-elevated);
			border-radius: 3px;
			font-family: Monaco, Consolas, 'Courier New', monospace;
			font-size: 85%;
			padding: 2px 4px;
		}

		.ql-code-block-container {
			background-color: #23241f;
			border-radius: 3px;
			color: #f8f8f2;
			font-family: Monaco, Consolas, 'Courier New', monospace;
			margin: 5px 0;
			overflow-x: auto;
			padding: 5px 10px;
		}

		.ql-code-block {
			white-space: pre-wrap;
		}

		table {
			border-collapse: collapse;
			table-layout: fixed;
			width: 100%;
		}

		td {
			border: 1px solid var(--text-muted);
			padding: 2px 5px;
		}

		/* Espaço pequeno entre a imagem e o texto antes e depois dela. */
		img {
			margin-block: 0.5rem;
		}
	}
</style>
