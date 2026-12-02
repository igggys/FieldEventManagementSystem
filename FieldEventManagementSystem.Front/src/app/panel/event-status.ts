export enum EventStatus {
  Received = 1,
  Assigned = 2,
  InProgress = 3,
  AwaitingInfo = 4,
  Closed = 5,
  Cancelled = 6,
}

export function isTerminal(status: EventStatus): boolean {
  return status === EventStatus.Closed || status === EventStatus.Cancelled;
}
