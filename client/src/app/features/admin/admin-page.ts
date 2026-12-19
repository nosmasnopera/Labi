import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { UserSummary } from '../../models';
import { AdminService } from '../../services/admin.service';
import { messageOf } from '../../shared/api';
import { formatDate, formatDuration } from '../../shared/time';

@Component({
  selector: 'app-admin-page',
  imports: [],
  templateUrl: './admin-page.html',
  styleUrl: './admin-page.scss',
})
export class AdminPage implements OnInit {
  private readonly admin = inject(AdminService);

  // Пользователи приложения со статистикой занятий.
  protected readonly users = this.admin.users;
  // Завершилась ли загрузка списка — успешная или с ошибкой.
  protected readonly loaded = signal(false);
  // Сообщение об ошибке последнего запроса.
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.admin
      .load()
      .pipe(finalize(() => this.loaded.set(true)))
      .subscribe({ error: (error: HttpErrorResponse) => this.error.set(messageOf(error)) });
  }

  // Администратор отмечается в списке отдельно.
  protected isAdmin(user: UserSummary): boolean {
    return user.role === 'admin';
  }

  protected readonly formatDate = formatDate;
  protected readonly formatDuration = formatDuration;
}
