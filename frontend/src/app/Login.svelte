<script lang="ts">
  import { tick } from 'svelte';
  import { ApiError, auth, platform, signIn } from './api.svelte';
  import { isMessage, preferences, savePreferences, t, type Language, type MessageKey } from './settings.svelte';

  let { onsettings }: { onsettings: () => void } = $props();

  let userName = $state('');
  let password = $state('');
  let busy = $state(false);
  let error = $state<Failure | null>(null);
  let isLinux = $state(false);
  let userInput: HTMLInputElement;
  let passwordInput: HTMLInputElement;
  const message = $derived(error ? t(error.key, error.values) : auth.notice && isMessage(auth.notice) ? t(auth.notice) : null);

  $effect(() => userInput.focus());
  void platform().then(value => (isLinux = value === 'linux'));

  const loopback = ['localhost', '127.0.0.1', '[::1]'].includes(location.hostname);
  const httpMode = location.protocol === 'http:' && !loopback;

  type Failure = { key: MessageKey; values?: Record<string, string | number> };

  function describe(failure: unknown): Failure {
    if (failure instanceof ApiError) {
      if (failure.code === 'throttled') return { key: 'throttled', values: { seconds: failure.retryAfter ?? 300 } };
      if (isMessage(failure.code)) return { key: failure.code };
      return { key: 'unknown', values: { code: failure.code } };
    }
    return { key: 'network' };
  }

  async function submit(event: SubmitEvent) {
    event.preventDefault();
    if (busy) return;
    busy = true;
    error = null;
    try {
      await signIn(userName.trim(), password);
    } catch (failure) {
      error = describe(failure);
    }
    password = '';
    busy = false;
    if (error) {
      await tick();
      passwordInput.focus();
    }
  }

  function changeLanguage(event: Event) {
    preferences.language = (event.currentTarget as HTMLSelectElement).value as Language;
    savePreferences();
  }
</script>

<main class="login-view">
  <div class="login-shell">
    <div class="login-actions">
      <span class="language-control">
        <select class="login-language" aria-label={t('language')} value={preferences.language} onchange={changeLanguage}>
          <option value="zh">简体中文</option><option value="en">English</option>
        </select>
        <svg viewBox="0 0 24 24" aria-hidden="true"><path d="m7 10 5 5 5-5" /></svg>
      </span>
      <button class="icon-button" type="button" aria-label={t('settings')} title={t('settings')} onclick={onsettings}>
        <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 7h16M4 17h16" /><circle cx="9" cy="7" r="3" /><circle cx="15" cy="17" r="3" /></svg>
      </button>
    </div>
    <form class="login-card" autocomplete="off" aria-labelledby="login-title" onsubmit={submit}>
      <div class="brand">
        <svg class="brand-mark" viewBox="0 0 200 200" aria-hidden="true"><path fill="currentColor" fill-rule="evenodd" d="M48 38H152Q164 38 164 50V122Q164 134 152 134H54Q50 134 50 138V158Q50 162 46 162H40Q36 162 36 158V50Q36 38 48 38Z M56 62H144Q150 62 150 68V114Q150 120 144 120H56Q50 120 50 114V68Q50 62 56 62Z" /><g class="brand-cutout"><circle cx="62" cy="50" r="3.2" /><circle cx="78" cy="50" r="3.2" /><circle cx="94" cy="50" r="3.2" /></g></svg>
        <span class="brand-name">pageway</span><span class="brand-tag">Explorer</span>
      </div>
      <p class="tagline">Everything is a page away</p>
      <div class="windows-avatar" aria-hidden="true"><svg viewBox="0 0 64 64"><circle cx="32" cy="22" r="11" /><path d="M12 56c1-13 9-20 20-20s19 7 20 20" /></svg></div>
      <div class="signin-heading"><h1 id="login-title">{t(isLinux ? 'loginTitleLinux' : 'loginTitle')}</h1><p>{t(isLinux ? 'loginHintLinux' : 'loginHint')}</p></div>
      <label><span>{t('username')}</span><input bind:this={userInput} bind:value={userName} name="username" type="text" required maxlength="512" autocomplete="username" spellcheck="false" autocapitalize="none" placeholder={t(isLinux ? 'usernamePlaceholderLinux' : 'usernamePlaceholder')} disabled={busy} /></label>
      <label><span>{t('password')}</span><input bind:this={passwordInput} bind:value={password} name="password" type="password" maxlength="1024" autocomplete="current-password" placeholder={t(isLinux ? 'passwordPlaceholderLinux' : 'passwordPlaceholder')} disabled={busy} /></label>
      {#if httpMode}<a class="security-notice" href="/">{t('httpNotice')}</a>{/if}
      {#if message}<p class="error" role="alert">{message}</p>{/if}
      <button class="button primary wide" type="submit" disabled={busy || !userName.trim()}>{busy ? t('signingIn') : t('signIn')}</button>
    </form>
  </div>
</main>
