export interface SessionInfo { user: string; platform: string; csrf: string; expires: number }
export interface LocationEntry { path: string; name: string; kind: string; label?: string; totalBytes?: number; freeBytes?: number }
export interface ShareEntry { remote: string; user?: string }
export interface FileEntry {
  name: string; directory: boolean; size?: number; modified?: number;
  hidden?: boolean; system?: boolean; readOnly?: boolean; link?: boolean;
}
export interface DirectoryHandlers {
  start(path: string, parent: string | null): void;
  items(items: FileEntry[]): void;
}

export class ApiError extends Error {
  constructor(readonly code: string, readonly status: number, readonly retryAfter?: number) { super(code); }
}

export const auth = $state<{ info: SessionInfo | null; checked: boolean; notice: string | null }>({ info: null, checked: false, notice: null });

const jsonHeaders = { 'Content-Type': 'application/json' };

async function failure(response: Response): Promise<ApiError> {
  let code = `http-${response.status}`;
  try {
    const body = await response.json();
    if (typeof body?.error === 'string') code = body.error;
  } catch {}
  const retry = Number(response.headers.get('Retry-After'));
  return new ApiError(code, response.status, Number.isFinite(retry) && retry > 0 ? retry : undefined);
}

async function send(path: string, init: RequestInit = {}): Promise<Response> {
  let response: Response;
  try {
    response = await fetch(path, { ...init, credentials: 'same-origin', cache: 'no-store' });
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error;
    throw new ApiError('network', 0);
  }
  if (response.ok) return response;
  const error = await failure(response);
  if (error.code === 'session' && auth.info) {
    auth.info = null;
    auth.notice = 'session';
  }
  throw error;
}

function authorized(path: string, init: RequestInit = {}): Promise<Response> {
  const headers = new Headers(init.headers);
  if (auth.info) headers.set('X-Pageway-CSRF', auth.info.csrf);
  return send(path, { ...init, headers });
}

export async function checkSession(): Promise<void> {
  try {
    auth.info = await (await send('/api/session')).json();
  } catch {
    auth.info = null;
  } finally {
    auth.checked = true;
  }
}

export async function platform(): Promise<string> {
  try {
    return (await (await send('/api/platform')).json()).platform;
  } catch {
    return 'windows';
  }
}

export async function signIn(userName: string, password: string): Promise<void> {
  const response = await send('/api/session', { method: 'POST', headers: jsonHeaders, body: JSON.stringify({ userName, password }) });
  auth.info = await response.json();
  auth.notice = null;
}

export async function signOut(): Promise<void> {
  try {
    await authorized('/api/session', { method: 'DELETE' });
  } finally {
    auth.info = null;
  }
}

export async function locations(signal?: AbortSignal): Promise<LocationEntry[]> {
  return (await authorized('/api/locations', { signal })).json();
}

export async function shareConnections(signal?: AbortSignal): Promise<ShareEntry[]> {
  return (await authorized('/api/shares', { signal })).json();
}

export async function connectShare(remote: string, userName: string | null, password: string | null): Promise<ShareEntry> {
  const response = await authorized('/api/shares', { method: 'POST', headers: jsonHeaders, body: JSON.stringify({ remote, userName, password }) });
  return response.json();
}

export async function disconnectShare(remote: string): Promise<void> {
  await authorized(`/api/shares?remote=${encodeURIComponent(remote)}`, { method: 'DELETE' });
}

export async function listDirectory(path: string, handlers: DirectoryHandlers, signal: AbortSignal): Promise<number> {
  const response = await authorized(`/api/directory?path=${encodeURIComponent(path)}`, { signal });
  const reader = response.body!.pipeThrough(new TextDecoderStream()).getReader();
  let buffer = '';
  for (;;) {
    const { value, done } = await reader.read();
    if (done) break;
    buffer += value;
    let newline: number;
    while ((newline = buffer.indexOf('\n')) >= 0) {
      const line = buffer.slice(0, newline);
      buffer = buffer.slice(newline + 1);
      const message = JSON.parse(line);
      switch (message.type) {
        case 'start': handlers.start(message.path, message.parent ?? null); break;
        case 'items': handlers.items(message.items); break;
        case 'end': return message.count;
        case 'error': throw new ApiError(message.error, response.status);
      }
    }
  }
  throw new ApiError('io-error', response.status);
}
