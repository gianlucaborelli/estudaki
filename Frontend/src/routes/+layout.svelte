<script lang="ts">
	import './layout.css';
	import '@fontsource-variable/manrope/wght.css';
	import '@fontsource-variable/inter/wght.css';
	import favicon from '$lib/assets/favicon.ico';
	import AppBar from '$lib/components/layout/AppBar.svelte';
	import Footer from '$lib/components/layout/Footer.svelte';
	import { onAnalyticsConsentChanged } from '$lib/analytics/analytics.service';
	import { startCookieConsent } from '$lib/consent/cookie-consent';

	let { children } = $props();

	$effect(() => {
		startCookieConsent(onAnalyticsConsentChanged);
	});
</script>

<svelte:head>
	<link rel="icon" href={favicon} />
</svelte:head>

<div class="app-layout">
	<AppBar />

	<main class="page-container">
		{@render children()}
	</main>

	<Footer />
</div>
