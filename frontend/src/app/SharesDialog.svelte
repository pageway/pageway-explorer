<script lang="ts">
  import { ApiError, connectShare, disconnectShare, shareConnections, type ShareEntry } from '../app/api.svelte';
  import { isMessage, t } from '../app/settings.svelte';

  let { open = $bindable(false), remote = $bindable(''), onconnected }:
    { open: boolean; remote: string; onconnected?: () => void } = $props();

  let dialog: HTMLDialogElement;
  let connections = $state.raw<ShareEntry[]>([]);
  let userName = $state('');
  let password = $state('');
  let loading = $state(false);
  let busy = $state(false);
  let failure = $state<string | null>(null);

  $effect(() => {
    if (open && !dialog.open) {
      failure = null;
      dialog.showModal();
      void refresh();
    } else if (!open && dialog.open) dialog.close();
  });

  function describe(error: unknown): string {
    if (error instanceof ApiError) return isMessage(error.code) ? t(error.code) : t('unknown', { code: error.code });
    return t('network');
  }

  async function refresh() {
    loading = true;
    try {
      connections = await shareConnections();
    } catch (error) {
      failure = describe(error);
    } finally {
      loading = false;
    }
  }

  async function connect(event: SubmitEvent) {
    event.preventDefault();
    const target = remote.trim();
    if (!target) return;
    busy = true;
    failure = null;
    try {
      await connectShare(target, userName.trim() || null, password || null);
      userName = '';
      password = '';
      await refresh();
      onconnected?.();
    } catch (error) {
      failure = describe(error);
    } finally {
      busy = false;
    }
  }

  async function disconnect(entry: ShareEntry) {
    busy = true;
    failure = null;
    try {
      await disconnectShare(entry.remote);
      await refresh();
    } catch (error) {
      failure = describe(error);
    } finally {
      busy = false;
    }
  }
</script>

<dialog bind:this={dialog} aria-labelledby="shares-title" onclose={() => (open = false)}>
  <h2 id="shares-title">{t('shares')}</h2>
  <p class="hint shares-hint">{t('sharesHint')}</p>
  <form class="shares-form" onsubmit={connect}>
    <label><span>{t('shareRemote')}</span>
      <input bind:value={remote} placeholder={t('shareRemotePlaceholder')} spellcheck="false" autocomplete="off" required />
    </label>
    <div class="shares-account">
      <label><span>{t('shareUser')}</span>
        <input bind:value={userName} type="text" placeholder={t('shareUserPlaceholder')} spellcheck="false" autocomplete="off" />
      </label>
      <label><span>{t('sharePassword')}</span>
        <input bind:value={password} type="password" autocomplete="off" />
      </label>
    </div>
    <div class="actions shares-connect"><button class="button primary" type="submit" disabled={busy}>{busy ? t('connecting') : t('connect')}</button></div>
  </form>
  {#if failure}<p class="error" role="alert">{failure}</p>{/if}
  {#if connections.length > 0}
    <ul class="shares-list">
      {#each connections as entry (entry.remote)}
        <li>
          <span class="share-remote">{entry.remote}</span>
          {#if entry.user}<span class="share-user">{entry.user}</span>{/if}
          <button class="share-disconnect" type="button" disabled={busy} onclick={() => disconnect(entry)}>{t('disconnect')}</button>
        </li>
      {/each}
    </ul>
  {:else if !loading && !failure}
    <p class="placeholder">{t('no-shares')}</p>
  {/if}
  <div class="actions"><button class="button" type="button" onclick={() => (open = false)}>{t('close')}</button></div>
</dialog>
