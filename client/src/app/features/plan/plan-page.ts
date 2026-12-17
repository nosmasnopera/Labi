import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { PlanEntry } from '../../models';
import { PlanService } from '../../services/plan.service';
import { messageOf } from '../../shared/api';
import {
  formatLongDate,
  formatMonthTitle,
  isSameDay,
  monthGrid,
  startOfMonth,
  toDateKey,
} from '../../shared/calendar';

@Component({
  selector: 'app-plan-page',
  imports: [FormsModule],
  templateUrl: './plan-page.html',
  styleUrl: './plan-page.scss',
})
export class PlanPage implements OnInit {
  private readonly planService = inject(PlanService);

  // Названия дней недели — с понедельника.
  protected readonly weekdays = ['пн', 'вт', 'ср', 'чт', 'пт', 'сб', 'вс'];
  protected readonly today = new Date();
  // Месяц, который показан в календаре (первое число).
  protected readonly month = signal(startOfMonth(this.today));
  // День, который выбран в календаре.
  protected readonly selectedDate = signal(this.today);
  // Текст новой записи плана.
  protected readonly newText = signal('');
  // Сообщение об ошибке последнего запроса.
  protected readonly error = signal<string | null>(null);

  // Записи показанного месяца, сгруппированные по дням.
  private readonly entriesByDate = computed(() => {
    const groups: Record<string, PlanEntry[]> = {};
    for (const entry of this.planService.entries()) {
      (groups[entry.date] ??= []).push(entry);
    }
    return groups;
  });

  protected readonly weeks = computed(() => monthGrid(this.month()));
  protected readonly monthTitle = computed(() => formatMonthTitle(this.month()));
  protected readonly selectedTitle = computed(() => formatLongDate(this.selectedDate()));
  protected readonly selectedEntries = computed(
    () => this.entriesByDate()[toDateKey(this.selectedDate())] ?? [],
  );

  ngOnInit(): void {
    this.load();
  }

  protected showMonth(offset: number): void {
    this.month.update((month) => new Date(month.getFullYear(), month.getMonth() + offset, 1));
    this.load();
  }

  protected select(date: Date): void {
    this.selectedDate.set(date);
  }

  // Сколько записей плана приходится на день.
  protected entryCount(date: Date): number {
    return this.entriesByDate()[toDateKey(date)]?.length ?? 0;
  }

  protected belongsToMonth(date: Date): boolean {
    return date.getMonth() === this.month().getMonth();
  }

  protected add(): void {
    const text = this.newText().trim();
    if (!text) return;
    this.newText.set('');
    this.run(() => this.planService.add(toDateKey(this.selectedDate()), text));
  }

  protected remove(entry: PlanEntry): void {
    if (confirm('Удалить запись плана?')) {
      this.run(() => this.planService.remove(entry.id));
    }
  }

  private load(): void {
    const month = this.month();
    this.run(() => this.planService.load(month.getFullYear(), month.getMonth()));
  }

  // Выполняет запрос к серверу и показывает сообщение, если он не удался.
  private run(request: () => Observable<unknown>): void {
    this.error.set(null);
    request().subscribe({ error: (error: HttpErrorResponse) => this.error.set(messageOf(error)) });
  }

  protected readonly isSameDay = isSameDay;
  protected readonly toDateKey = toDateKey;
}
