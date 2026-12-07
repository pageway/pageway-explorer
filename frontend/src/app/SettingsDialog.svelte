<script lang="ts">
  import { preferences, savePreferences, t, type Language, type Theme } from './settings.svelte';

  let { open = $bindable(false) }: { open: boolean } = $props();
  let dialog: HTMLDialogElement;
  let storageFailed = $state(false);

  $effect(() => {
    if (open && !dialog.open) {
      storageFailed = false;
      dialog.showModal();
    } else if (!open && dialog.open) dialog.close();
  });

  function update(apply: () => void) {
    apply();
    storageFailed = !savePreferences();
  }
</script>

<dialog bind:this={dialog} aria-labelledby="settings-title" onclose={() => (open = false)}>
  <h2 id="settings-title">{t('settings')}</h2>
  <div class="settings-appearance">
    <label><span>{t('language')}</span>
      <select value={preferences.language} onchange={event => update(() => (preferences.language = event.currentTarget.value as Language))}>
        <option value="zh">简体中文</option><option value="en">English</option>
      </select>
    </label>
    <label><span>{t('theme')}</span>
      <select value={preferences.theme} onchange={event => update(() => (preferences.theme = event.currentTarget.value as Theme))}>
        <option value="system">{t('system')}</option><option value="light">{t('light')}</option><option value="dark">{t('dark')}</option>
      </select>
    </label>
  </div>
  {#if storageFailed}<p class="error" role="alert">{t('storageError')}</p>{/if}
  <div class="actions"><button class="button" type="button" onclick={() => (open = false)}>{t('close')}</button></div>
</dialog>
