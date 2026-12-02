import { Component, input } from '@angular/core';
import { PanelNotice } from './panel.models';

@Component({
  selector: 'app-notices',
  templateUrl: './notices.html',
  styleUrl: './panel.css',
})
export class Notices {
  readonly notices = input<readonly PanelNotice[]>([]);
}
