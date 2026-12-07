<script lang="ts">
  import { ApiError, listDirectory, locations, signOut, type FileEntry, type LocationEntry, type SessionInfo } from '../app/api.svelte';
  import SharesDialog from '../app/SharesDialog.svelte';
  import { onMount } from 'svelte';
  import { isMessage, preferences, t, type MessageKey } from '../app/settings.svelte';

  let { info, onsettings }: { info: SessionInfo; onsettings: () => void } = $props();

  const secure = location.protocol === 'https:';
  const separator = '\\';

  let places = $state.raw<LocationEntry[]>([]);
  let current = $state<string | null>(null);
  let parent = $state<string | null>(null);
  let items = $state.raw<FileEntry[]>([]);
  let loading = $state(false);
  let failure = $state<{ target: string; error: unknown; partial: boolean } | null>(null);
  let address = $state('');
  let history = $state.raw<string[]>([]);
  let historyIndex = $state(-1);
  let controller: AbortController | null = null;
  let sharesOpen = $state(false);
  let shareRemote = $state('');

  const collator = $derived(new Intl.Collator(preferences.language === 'zh' ? 'zh-CN' : 'en', { numeric: true, sensitivity: 'base' }));
  const sorted = $derived([...items].sort((a, b) => Number(b.directory) - Number(a.directory) || collator.compare(a.name, b.name)));
  const dateFormat = $derived(new Intl.DateTimeFormat(preferences.language === 'zh' ? 'zh-CN' : 'en', { dateStyle: 'short', timeStyle: 'short' }));

  function describe(error: unknown): string {
    if (error instanceof ApiError) return isMessage(error.code) ? t(error.code) : t('unknown', { code: error.code });
    return t('network');
  }

  function bytes(value: number): string {
    const units = ['B', 'KB', 'MB', 'GB', 'TB'];
    let size = value;
    let unit = 0;
    while (size >= 1024 && unit < units.length - 1) { size /= 1024; unit++; }
    return `${size.toLocaleString(undefined, { maximumFractionDigits: unit === 0 ? 0 : 1 })} ${units[unit]}`;
  }

  function placeLabel(place: LocationEntry): string {
    if (place.kind === 'home') return t('home');
    const kind: MessageKey = place.kind === 'network' ? 'network-drive' : isMessage(place.kind) ? place.kind : 'other';
    return `${place.label || t(kind)} (${place.name})`;
  }

  function child(name: string): string {
    return current!.endsWith(separator) ? current + name : current + separator + name;
  }

  async function navigate(target: string, record = true) {
    controller?.abort();
    const request = new AbortController();
    controller = request;
    loading = true;
    failure = null;
    address = target;
    let started = false;
    try {
      await listDirectory(target, {
        start(path, up) {
          if (request.signal.aborted) return;
          started = true;
          current = path;
          parent = up;
          address = path;
          items = [];
          if (record) {
            history = [...history.slice(0, historyIndex + 1), path];
            historyIndex = history.length - 1;
          }
        },
        items(batch) {
          if (!request.signal.aborted) items = items.concat(batch);
        },
      }, request.signal);
    } catch (error) {
      if (request.signal.aborted) return;
      failure = { target, error, partial: started };
      if (!started) address = current ?? target;
    } finally {
      if (controller === request) {
        loading = false;
        controller = null;
      }
    }
  }

  function go(offset: number) {
    const index = historyIndex + offset;
    if (index < 0 || index >= history.length) return;
    historyIndex = index;
    void navigate(history[index], false);
  }

  function submitAddress(event: SubmitEvent) {
    event.preventDefault();
    const target = address.trim();
    if (target) void navigate(target);
  }

  async function exit() {
    controller?.abort();
    await signOut().catch(() => {});
  }

  function shareRootOf(target: string): string {
    const trimmed = target.trim();
    if (!trimmed.startsWith('\\\\')) return '';
    const parts = trimmed.slice(2).split('\\');
    return parts.length >= 2 && parts[0] && parts[1] ? `\\\\${parts[0]}\\${parts[1]}` : '';
  }

  function openShares(target?: string) {
    shareRemote = target ? shareRootOf(target) : '';
    sharesOpen = true;
  }

  function sharesConnected() {
    if (failure?.target) void navigate(failure.target);
  }

  onMount(() => {
    const request = new AbortController();
    locations(request.signal).then(result => {
      places = result;
      const start = result.find(place => place.kind === 'home') ?? result[0];
      if (start) void navigate(start.path);
    }).catch(error => {
      if (!request.signal.aborted) failure = { target: '', error, partial: false };
    });
    return () => {
      request.abort();
      controller?.abort();
    };
  });
</script>

<section class="explorer">
  <header class="toolbar">
    <div class="session-identity">
      {#if secure}
        <svg class="secure-icon" viewBox="0 0 16 16" role="img" aria-label={t('secure')}><title>{t('secure')}</title><rect x="3" y="7" width="10" height="7" rx="1.5" /><path d="M5 7V5a3 3 0 0 1 6 0v2" /></svg>
      {:else}
        <svg class="limited-icon" viewBox="0 0 16 16" role="img" aria-label={t('httpMode')}><title>{t('httpMode')}</title><path d="M8 2.5 14.5 13.5h-13z" /><path d="M8 6.5v3.2M8 11.6h.01" /></svg>
      {/if}
      <strong>{info.user}</strong>
      {#if !secure}<span class="mode">{t('httpMode')}</span>{/if}
    </div>
    <nav class="tools">
      <button class="tool" type="button" title={t('shares')} onclick={() => openShares()}><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5a3.5 3.5 0 1 0 .7 6.9M19 12.5a3.5 3.5 0 1 1-.7 6.9" /><path d="M8.5 15.5h7" /><path d="M7.8 6.5h8.4a1.8 1.8 0 0 1 0 3.6H7.8a1.8 1.8 0 1 1 0-3.6z" /></svg><span>{t('shares')}</span></button>
      <button class="tool" type="button" title={t('settings')} onclick={onsettings}><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 7h16M4 17h16" /><circle cx="9" cy="7" r="3" /><circle cx="15" cy="17" r="3" /></svg><span>{t('settings')}</span></button>
      <button class="tool danger-hover" type="button" title={t('signOut')} onclick={exit}><svg viewBox="0 0 16 16" aria-hidden="true"><path d="M8 2v5.5" /><path d="M4.6 4.4a5 5 0 1 0 6.8 0" /></svg><span>{t('signOut')}</span></button>
    </nav>
  </header>
  <div class="navigation">
    <button class="tool" type="button" title={t('back')} aria-label={t('back')} disabled={historyIndex <= 0} onclick={() => go(-1)}><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M19 12H5m6-6-6 6 6 6" /></svg></button>
    <button class="tool" type="button" title={t('forward')} aria-label={t('forward')} disabled={historyIndex >= history.length - 1} onclick={() => go(1)}><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12h14m-6-6 6 6-6 6" /></svg></button>
    <button class="tool" type="button" title={t('up')} aria-label={t('up')} disabled={!parent} onclick={() => parent && navigate(parent)}><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 19V5m-6 6 6-6 6 6" /></svg></button>
    <button class="tool" type="button" title={t('refresh')} aria-label={t('refresh')} disabled={!current} onclick={() => current && navigate(current, false)}><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M20 12a8 8 0 1 1-2.3-5.7M20 4v5h-5" /></svg></button>
    <form onsubmit={submitAddress}>
      <input bind:value={address} aria-label={t('address')} spellcheck="false" autocomplete="off" />
    </form>
  </div>
  <div class="workspace">
    <aside class="locations">
      <h2>{t('locations')}</h2>
      {#each places as place (place.path)}
        <button class="location" class:current={current === place.path} type="button" onclick={() => navigate(place.path)}>
          <span>{placeLabel(place)}</span>
          {#if place.totalBytes != null && place.freeBytes != null}<small>{t('freeOf', { free: bytes(place.freeBytes), total: bytes(place.totalBytes) })}</small>{/if}
        </button>
      {/each}
    </aside>
    <div class="contents">
      <div class="listing">
        {#if failure && !failure.partial}
          <p class="placeholder error" role="alert">{failure.target ? failure.target + (preferences.language === 'zh' ? '：' : ': ') : ''}{describe(failure.error)}
            {#if failure.error instanceof ApiError && (failure.error.code === 'network-auth' || failure.error.code === 'access-denied') && shareRootOf(failure.target)}
              <button class="button primary share-entry" type="button" onclick={() => openShares(failure?.target)}>{t('use-share-credentials')}</button>
            {/if}
          </p>
        {:else if current}
          <table>
            <thead><tr><th class="col-name">{t('name')}</th><th class="col-modified">{t('modified')}</th><th class="col-kind">{t('kind')}</th><th class="col-size">{t('size')}</th></tr></thead>
            <tbody>
              {#each sorted as item (item.name)}
                <tr class="item" class:hidden-item={item.hidden} ondblclick={() => item.directory && navigate(child(item.name))}>
                  <td class="col-name"><span class="item-name">
                    {#if item.directory}<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 6a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z" /></svg>
                    {:else}<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z" /><path d="M14 3v6h6" /></svg>{/if}
                    <span>{item.name}</span></span></td>
                  <td class="col-modified">{item.modified != null ? dateFormat.format(item.modified) : ''}</td>
                  <td class="col-kind">{item.directory ? t('folder') : t('file')}</td>
                  <td class="col-size">{!item.directory && item.size != null ? bytes(item.size) : ''}</td>
                </tr>
              {/each}
            </tbody>
          </table>
          {#if !loading && items.length === 0 && !failure}<p class="placeholder">{t('empty')}</p>{/if}
        {/if}
      </div>
      <footer class="status" role="status">
        {#if loading}<span>{items.length ? t('loadingCount', { count: items.length }) : t('loading')}</span>
        {:else if current && !failure}<span>{t('itemCount', { count: items.length })}</span>{/if}
        {#if failure?.partial}<span class="error">{t('partial', { count: items.length })}{describe(failure.error)}</span>{/if}
      </footer>
    </div>
  </div>
  <SharesDialog bind:open={sharesOpen} bind:remote={shareRemote} onconnected={sharesConnected} />
</section>
