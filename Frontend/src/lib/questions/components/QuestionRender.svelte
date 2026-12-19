<script lang="ts">
	import type { Question } from '$lib/questions/types/question';

	import ContentRender from './ContentRender.svelte';

	import QuestionHeader from './QuestionHeader.svelte';
	import {
		trackQuestionAttempt,
		trackQuestionView,
		type QuestionViewContext
	} from '$lib/analytics/analytics.service';
	import { onFirstVisible } from '$lib/analytics/visibility';

	type Props = {
		question: Question;
		class?: string;
		viewContext?: QuestionViewContext;
	};

	let { question, class: className = '', viewContext = 'Direct' }: Props = $props();
	let selectedChoices = $state<string[]>([]);
	let attemptSent = $state(false);
	let hasSelection = $derived(selectedChoices.length > 0);
	let card = $state<HTMLElement>();

	$effect(() => {
		void question.questionId;
		selectedChoices = [];
		attemptSent = false;
	});

	// Na página da questão a visualização conta ao abrir; na busca, só quando a questão entra na tela.
	$effect(() => {
		const questionId = question.questionId;
		const context = viewContext;
		if (!questionId) return;
		if (context === 'Direct') {
			trackQuestionView(questionId, context);
			return;
		}
		if (card) return onFirstVisible(card, () => trackQuestionView(questionId, context));
	});

	function handleChoiceChange(option: string) {
		if (!attemptSent && selectedChoices.includes(option)) {
			attemptSent = true;
			trackQuestionAttempt(question.questionId, option);
		}
	}
</script>

<div bind:this={card} class={`question-card ${className}`}>
	<div class="question-card-head">
		<QuestionHeader {question} />
	</div>

	<div class="content">
		{#if question.questionSupports.length > 0}
			<div class="question-support">
				{#each question.questionSupports as support (support.id)}
					<ContentRender content={support.content} />
				{/each}
			</div>
		{/if}
		<div class="statement">
			<ContentRender content={question.statement} />
		</div>
	</div>

	<fieldset class="choices">
		{#each question.choices as choice (choice.option)}
			<label
				class:choice-selected={selectedChoices.includes(choice.option)}
				class:choice-correct={hasSelection && choice.isCorrect}
				class:choice-incorrect={hasSelection && !choice.isCorrect}
				class="choice"
			>
				<input
					type="checkbox"
					value={choice.option}
					bind:group={selectedChoices}
					onchange={() => handleChoiceChange(choice.option)}
				/>
				<span class="choice-option" aria-hidden="true">{choice.option}</span>
				<ContentRender content={choice.explanation} />
			</label>
		{/each}
	</fieldset>
</div>

<style>
	.question-card {
		margin-top: 1.5rem;
		border-top: 1px solid var(--border);
		padding-top: 1.5rem;
	}

	.question-card-head {
		padding-bottom: 1.5rem;
	}

	.question-support {
		margin-bottom: 1.25rem;
		padding: 0 3rem;
		font-size: 0.9375rem;
	}

	.statement {
		font-size: 1rem;
		line-height: 1.3;
	}

	.choices {
		display: grid;
		gap: 0.5rem;
		min-width: 0;
		margin: 0;
		padding: 1.25rem 0 0;
		border: 0;
	}

	.choice {
		display: flex;
		gap: 0.875rem;
		align-items: flex-start;
		padding: 0.875rem 1rem;
		border: 1px solid var(--border);
		border-radius: 0.375rem;
		color: var(--text);
		cursor: pointer;
		line-height: 1.55;
		line-height: 1.7;
		font-size: 0.9rem;
		transition:
			border-color 0.18s ease,
			background-color 0.18s ease;
	}

	.choice:hover {
		border-color: var(--tertiary);
	}

	.choice-selected {
		border-color: var(--tertiary);
		background-color: color-mix(in srgb, var(--tertiary) 9%, transparent);
	}

	.choice-correct {
		border-color: var(--primary);
		background-color: color-mix(in srgb, var(--primary) 12%, transparent);
	}

	.choice-incorrect {
		border-color: var(--secondary);
		background-color: color-mix(in srgb, var(--secondary) 9%, transparent);
	}

	.choice input {
		position: absolute;
		opacity: 0;
		width: 1px;
		height: 1px;
		pointer-events: none;
	}

	.choice-option {
		display: grid;
		flex: 0 0 1.5rem;
		width: 1.5rem;
		height: 1.5rem;
		margin-top: 0.05rem;
		border: 1px solid var(--tertiary);
		border-radius: 0.25rem;
		color: var(--tertiary);
		font-size: 0.75rem;
		font-weight: 700;
		line-height: 1;
		place-items: center;
	}

	.choice-selected .choice-option {
		background-color: var(--tertiary);
		color: var(--text);
	}

	.choice-correct .choice-option {
		border-color: var(--primary);
		background-color: color-mix(in srgb, var(--primary) 70%, transparent);
		color: var(--text);
	}

	.choice-incorrect .choice-option {
		border-color: var(--secondary);
		background-color: color-mix(in srgb, var(--secondary) 70%, transparent);
		color: var(--text);
	}

	.choice:has(input:focus-visible) {
		outline: 2px solid var(--tertiary);
		outline-offset: 2px;
	}

	.choice :global(.question-content) {
		min-width: 0;
		flex: 1;
	}

	@media (max-width: 640px) {
		.question-card-head {
			grid-template-columns: 1fr;
			grid-template-areas:
				'notice'
				'exam'
				'positions';
			gap: 0.625rem;
		}

		.positions {
			max-width: none;
			text-align: left;
		}

		.header-actions {
			margin-left: 0;
		}
	}
</style>
