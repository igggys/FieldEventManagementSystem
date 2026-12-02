import { Component, input, output, signal } from '@angular/core';
import { PanelEvent } from '../panel/panel.models';

@Component({
  selector: 'app-claim-request',
  templateUrl: './claim-request.html',
  styleUrl: '../panel/panel.css',
})
export class ClaimRequest {
  readonly freeEvents = input<readonly PanelEvent[]>([]);
  readonly claim = output<string>();

  protected readonly chosenId = signal('');

  protected onChoose(event: Event): void {
    this.chosenId.set((event.target as HTMLSelectElement).value);
  }

  protected submit(event: SubmitEvent): void {
    event.preventDefault();
    if (this.chosenId() === '') {
      return;
    }

    this.claim.emit(this.chosenId());
    this.chosenId.set('');
  }
}
