import { Component, input } from '@angular/core';
import { EmployeePresence } from '../panel/employee-presence';
import { presenceLabel } from '../panel/panel-labels';
import { PanelOperator } from '../panel/panel.models';

@Component({
  selector: 'app-operator-board',
  templateUrl: './operator-board.html',
  styleUrl: '../panel/panel.css',
})
export class OperatorBoard {
  readonly operators = input<readonly PanelOperator[]>([]);

  protected readonly online = EmployeePresence.Online;
  protected readonly presenceLabel = presenceLabel;
}
