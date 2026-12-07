const messages = {
  zh: {
    loginTitle: 'Windows 登录', loginHint: '使用这台电脑的 Windows 账户', username: '用户名', password: '密码',
    loginTitleLinux: 'Linux 登录', loginHintLinux: '使用这台电脑的 Linux 账户',
    usernamePlaceholder: 'Windows 用户名', passwordPlaceholder: 'Windows 密码',
    usernamePlaceholderLinux: 'Linux 用户名', passwordPlaceholderLinux: 'Linux 密码',
    signIn: '登录', signingIn: '正在登录…',
    httpNotice: 'HTTP 模式：账号、会话和文件未经 HTTPS 加密；部分浏览器能力不可用。点此改用 HTTPS。',
    language: '语言', theme: '外观', system: '跟随系统', light: '浅色', dark: '深色', settings: '设置',
    save: '保存', close: '关闭', storageError: '浏览器不允许保存设置。',
    'invalid-credentials': '用户名或密码不正确。',
    'invalid-user-name': '用户名格式无效。可使用“用户名”“计算机名\\用户名”“域\\用户名”或 UPN。',
    'invalid-request': '请输入用户名和密码。',
    'account-restricted': '账户限制阻止了此次登录，例如空密码账户只能在本机控制台登录。',
    'logon-hours': '当前时间不允许该账户登录。', 'workstation-restricted': '该账户不允许登录这台电脑。',
    'password-expired': '密码已过期，请先在 Windows 中修改密码。', 'password-must-change': '登录前必须修改密码，请先在 Windows 中修改。',
    'account-disabled': '账户已禁用。', 'account-expired': '账户已过期。', 'account-locked': '账户已锁定，请稍后再试或联系管理员。',
    'logon-type-denied': '系统策略不允许该账户以网络方式登录这台电脑。',
    'domain-unavailable': '无法联系域控制器，请检查网络后重试。', 'logon-failed': 'Windows 拒绝了这次登录。',
    throttled: '失败次数过多，请 {seconds} 秒后再试。', busy: '登录请求较多，请稍后再试。',
    'too-many-sessions': '已登录的会话过多，请稍后再试。', origin: '请求来源校验失败，请刷新页面后重试。',
    csrf: '页面状态已失效，请刷新页面后重试。', session: '会话已失效，请重新登录。',
    network: '无法连接 Pageway Explorer，请检查网络后重试。', unknown: '操作失败（{code}）。',
    signOut: '注销', secure: '安全连接', httpMode: 'HTTP 模式：未经 HTTPS 加密',
    locations: '位置', address: '地址', go: '转到', back: '后退', forward: '前进', up: '向上', refresh: '刷新',
    name: '名称', modified: '修改日期', kind: '类型', size: '大小', folder: '文件夹', file: '文件',
    loading: '正在加载…', loadingCount: '正在加载，已读取 {count} 项', itemCount: '{count} 个项目', empty: '此文件夹为空。',
    partial: '读取中断，已显示 {count} 项：', home: '主文件夹', fixed: '本地磁盘', removable: '可移动磁盘',
    'network-drive': '网络驱动器', optical: 'CD 驱动器', other: '驱动器', freeOf: '{free} 可用，共 {total}',
    'not-found': '找不到该位置。', 'access-denied': '拒绝访问。', 'invalid-path': '路径无效，请输入完整的 Windows 路径或 UNC 路径。',
    'not-directory': '该路径不是文件夹。', protected: '这是 Pageway Explorer 的受保护目录，不能通过网页访问。',
    'device-not-ready': '设备未就绪。', 'in-use': '该位置正被其他程序占用。', 'network-unavailable': '无法访问该网络位置。',
    'credential-conflict': '已使用其他凭据连接到该服务器（系统错误 1219）。', 'network-auth': '网络位置拒绝了当前账户的凭据。',
    'io-error': '读取失败。',
    'invalid-ssh-user-name': '用户名无效。使用这台电脑上的 Linux 账户名。',
    'host-key-mismatch': 'SSH 主机密钥与系统记录不一致，服务已拒绝连接。请管理员确认本机 SSH 配置。',
    'endpoint-unavailable': '无法连接本机的 SSH 服务，请确认 openssh-server 已安装并正在运行。',
    shares: '共享连接', sharesHint: '使用其他凭据连接网络共享，凭据仅用于本次连接，不会保存。',
    shareRemote: '共享路径', shareRemotePlaceholder: '\\\\服务器\\共享名', shareUser: '共享账号（可选）',
    shareUserPlaceholder: '留空使用当前账户', sharePassword: '共享密码', connect: '连接', connecting: '正在连接…',
    disconnect: '断开', 'no-shares': '当前没有共享连接。', 'not-connected': '没有到该共享的连接。',
    'unreachable': '连接共享超时，请检查服务器地址和网络后重试。', 'use-share-credentials': '输入共享凭据',
  },
  en: {
    loginTitle: 'Windows sign-in', loginHint: 'Use the Windows account on this PC', username: 'Username', password: 'Password',
    loginTitleLinux: 'Linux sign-in', loginHintLinux: 'Use the Linux account on this PC',
    usernamePlaceholder: 'Windows username', passwordPlaceholder: 'Windows password',
    usernamePlaceholderLinux: 'Linux username', passwordPlaceholderLinux: 'Linux password',
    signIn: 'Sign in', signingIn: 'Signing in…',
    httpNotice: 'HTTP mode: your account, session and files are not encrypted by HTTPS, and some browser features are unavailable. Select to switch to HTTPS.',
    language: 'Language', theme: 'Appearance', system: 'System', light: 'Light', dark: 'Dark', settings: 'Settings',
    save: 'Save', close: 'Close', storageError: 'Browser settings storage is unavailable.',
    'invalid-credentials': 'The username or password is incorrect.',
    'invalid-user-name': 'Invalid username. Use username, PC\\username, DOMAIN\\username or a UPN.',
    'invalid-request': 'Enter a username and password.',
    'account-restricted': 'An account restriction prevented this sign-in. For example, accounts with blank passwords can only sign in at the console.',
    'logon-hours': 'This account is not allowed to sign in at this time.', 'workstation-restricted': 'This account is not allowed to sign in to this PC.',
    'password-expired': 'The password has expired. Change it in Windows first.', 'password-must-change': 'The password must be changed before signing in. Change it in Windows first.',
    'account-disabled': 'The account is disabled.', 'account-expired': 'The account has expired.', 'account-locked': 'The account is locked. Try again later or contact an administrator.',
    'logon-type-denied': 'System policy does not allow this account to sign in to this PC over the network.',
    'domain-unavailable': 'Cannot contact a domain controller. Check the network and try again.', 'logon-failed': 'Windows rejected this sign-in.',
    throttled: 'Too many failed attempts. Try again in {seconds} seconds.', busy: 'Too many sign-in requests. Try again later.',
    'too-many-sessions': 'Too many active sessions. Try again later.', origin: 'Request origin check failed. Reload the page and try again.',
    csrf: 'The page state has expired. Reload the page and try again.', session: 'Your session has expired. Sign in again.',
    network: 'Cannot reach Pageway Explorer. Check the network and try again.', unknown: 'The operation failed ({code}).',
    signOut: 'Sign out', secure: 'Secure connection', httpMode: 'HTTP mode: not encrypted by HTTPS',
    locations: 'Locations', address: 'Address', go: 'Go', back: 'Back', forward: 'Forward', up: 'Up', refresh: 'Refresh',
    name: 'Name', modified: 'Date modified', kind: 'Type', size: 'Size', folder: 'Folder', file: 'File',
    loading: 'Loading…', loadingCount: 'Loading, {count} items read', itemCount: '{count} items', empty: 'This folder is empty.',
    partial: 'Reading stopped after {count} items: ', home: 'Home', fixed: 'Local Disk', removable: 'Removable Disk',
    'network-drive': 'Network Drive', optical: 'CD Drive', other: 'Drive', freeOf: '{free} free of {total}',
    'not-found': 'The location cannot be found.', 'access-denied': 'Access is denied.', 'invalid-path': 'Invalid path. Enter a full Windows or UNC path.',
    'not-directory': 'The path is not a folder.', protected: 'This is a protected Pageway Explorer directory and cannot be accessed from the web.',
    'device-not-ready': 'The device is not ready.', 'in-use': 'The location is in use by another program.', 'network-unavailable': 'The network location is unavailable.',
    'credential-conflict': 'This server is already connected with different credentials (system error 1219).', 'network-auth': 'The network location rejected the current account’s credentials.',
    'io-error': 'Read failed.',
    'invalid-ssh-user-name': 'Invalid username. Use a Linux account on this PC.',
    'host-key-mismatch': 'The SSH host key does not match the system records, so the connection was rejected. Ask an administrator to check the SSH configuration on this PC.',
    'endpoint-unavailable': 'Cannot reach the SSH service on this PC. Make sure openssh-server is installed and running.',
    shares: 'Share connections', sharesHint: 'Connect to network shares with other credentials. Credentials are used only for this connection and are not saved.',
    shareRemote: 'Share path', shareRemotePlaceholder: '\\\\server\\share', shareUser: 'Share account (optional)',
    shareUserPlaceholder: 'Leave blank to use the current account', sharePassword: 'Share password', connect: 'Connect', connecting: 'Connecting…',
    disconnect: 'Disconnect', 'no-shares': 'No share connections yet.', 'not-connected': 'No connection to that share.',
    'unreachable': 'The share did not respond in time. Check the server address and network.', 'use-share-credentials': 'Enter share credentials',
  },
} satisfies Record<string, Record<string, string>>;

export type MessageKey = keyof typeof messages.zh;
export type Language = 'zh' | 'en';
export type Theme = 'system' | 'light' | 'dark';

const storageKey = 'pageway.explorer.preferences';
const media = window.matchMedia('(prefers-color-scheme: dark)');

export const preferences = $state<{ language: Language; theme: Theme }>({ language: 'zh', theme: 'system' });
const system = $state({ dark: media.matches });
media.addEventListener('change', () => { system.dark = media.matches; });

try {
  const value = JSON.parse(localStorage.getItem(storageKey) || '{}');
  if (value.language === 'en') preferences.language = 'en';
  if (['system', 'light', 'dark'].includes(value.theme)) preferences.theme = value.theme;
} catch {}

export function isMessage(key: string): key is MessageKey { return Object.hasOwn(messages.zh, key); }

export function t(key: MessageKey, values: Record<string, string | number> = {}): string {
  return messages[preferences.language][key].replace(/\{(\w+)\}/g, (match, name: string) => name in values ? String(values[name]) : match);
}

export function isDark(): boolean { return preferences.theme === 'dark' || preferences.theme === 'system' && system.dark; }

export function savePreferences(): boolean {
  try {
    localStorage.setItem(storageKey, JSON.stringify(preferences));
    return true;
  } catch {
    return false;
  }
}

export function applyAppearance(): void {
  document.documentElement.lang = preferences.language === 'zh' ? 'zh-CN' : 'en';
  document.documentElement.dataset.theme = isDark() ? 'dark' : 'light';
}
