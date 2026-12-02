import { Injectable, signal } from '@angular/core';

export type DeepLinkRole = 'manager' | 'operator';

const eventPattern =
  /(?:^|[/?#])(?:(manager|operator)\/)?event\/([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})/i;

@Injectable({ providedIn: 'root' })
export class DeepLink {
  private readonly eventIdState = signal<string | null>(null);
  private readonly roleState = signal<DeepLinkRole | null>(null);

  readonly eventId = this.eventIdState.asReadonly();
  readonly role = this.roleState.asReadonly();

  constructor() {
    this.read();
    window.addEventListener('hashchange', () => this.read());
  }

  clear(): void {
    this.eventIdState.set(null);
    this.roleState.set(null);
    if (location.hash.toLowerCase().includes('/event/')) {
      const path = `${location.pathname}${location.search}`;
      history.replaceState(null, '', path.length > 0 ? path : '/');
    }
  }

  private read(): void {
    const parsed = parseEventDeepLink(location.hash, location.search);
    this.roleState.set(parsed.role);
    this.eventIdState.set(parsed.eventId);
  }
}

export function parseEventDeepLink(
  hash: string,
  search = '',
): { role: DeepLinkRole | null; eventId: string | null } {
  const source = `${hash} ${search}`;
  const match = eventPattern.exec(source);
  if (!match) {
    return { role: null, eventId: null };
  }

  const role = match[1]?.toLowerCase();
  return {
    role: role === 'manager' || role === 'operator' ? role : null,
    eventId: match[2].toLowerCase(),
  };
}
