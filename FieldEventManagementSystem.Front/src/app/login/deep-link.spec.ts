import { parseEventDeepLink } from './deep-link';

describe('parseEventDeepLink', () => {
  it('reads a manager event hash', () => {
    const parsed = parseEventDeepLink('#/manager/event/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee');
    expect(parsed.role).toBe('manager');
    expect(parsed.eventId).toBe('aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee');
  });

  it('reads an operator event hash', () => {
    const parsed = parseEventDeepLink('#/operator/event/AAAAAAAA-BBBB-CCCC-DDDD-EEEEEEEEEEEE');
    expect(parsed.role).toBe('operator');
    expect(parsed.eventId).toBe('aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee');
  });

  it('returns nothing without an event id', () => {
    expect(parseEventDeepLink('#/board')).toEqual({ role: null, eventId: null });
  });
});
