import { Component, computed, input, output } from '@angular/core';

export interface WorkspaceItem {
  id: string;
  label: string;
}

@Component({
  selector: 'app-workspace',
  templateUrl: './workspace.html',
  styleUrl: './workspace.css',
})
export class Workspace {
  readonly role = input.required<string>();
  readonly name = input.required<string>();
  readonly items = input.required<readonly WorkspaceItem[]>();
  readonly section = input.required<string>();
  readonly connected = input(false);
  readonly sectionChange = output<string>();
  readonly logout = output<void>();

  protected readonly title = computed(
    () => this.items().find((item) => item.id === this.section())?.label ?? '',
  );

  protected open(id: string): void {
    this.sectionChange.emit(id);
  }
}
