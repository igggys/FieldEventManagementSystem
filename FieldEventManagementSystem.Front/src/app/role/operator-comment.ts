import { Component, input, output, signal } from '@angular/core';

@Component({
  selector: 'app-operator-comment',
  templateUrl: './operator-comment.html',
  styleUrl: '../panel/panel.css',
})
export class OperatorComment {
  readonly eventSelected = input(false);
  readonly eventTitle = input<string | null>(null);
  readonly sendComment = output<string>();

  protected readonly text = signal('');

  protected onText(event: Event): void {
    this.text.set((event.target as HTMLTextAreaElement).value);
  }

  protected submit(event: SubmitEvent): void {
    event.preventDefault();
    const comment = this.text().trim();
    if (!this.eventSelected() || comment === '') {
      return;
    }

    this.sendComment.emit(comment);
    this.text.set('');
  }
}
