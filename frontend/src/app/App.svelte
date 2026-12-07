<script lang="ts">
  import Explorer from '../explorer/Explorer.svelte';
  import { auth, checkSession } from './api.svelte';
  import Login from './Login.svelte';
  import SettingsDialog from './SettingsDialog.svelte';
  import { applyAppearance } from './settings.svelte';

  let settingsOpen = $state(false);

  $effect(applyAppearance);

  void checkSession();
</script>

{#if auth.checked}
  {#if auth.info}
    <Explorer info={auth.info} onsettings={() => (settingsOpen = true)} />
  {:else}
    <Login onsettings={() => (settingsOpen = true)} />
  {/if}
{/if}
<SettingsDialog bind:open={settingsOpen} />
