import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { MainRecordsFacade } from './main-records.facade';
import { AppHeaderComponent } from '../../shared/components/app-header/app-header.component';

@Component({
  selector: 'app-main-records',
  providers: [MainRecordsFacade],
  imports: [DatePipe, AppHeaderComponent],
  templateUrl: './main-records.component.html',
  styleUrl: './main-records.component.scss',
})
export class MainRecordsComponent {
  protected readonly facade = inject(MainRecordsFacade);
}