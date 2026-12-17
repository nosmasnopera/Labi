import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { FieldErrors, fieldErrorsOf } from '../../shared/api';

@Component({
  selector: 'app-login-page',
  imports: [FormsModule],
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  // Что показано на странице: вход или регистрация.
  protected readonly registering = signal(false);
  // Поля формы.
  protected readonly login = signal('');
  protected readonly password = signal('');
  // Ошибки формы: имя поля → текст ошибки. Для общей ошибки используется ключ form.
  protected readonly errors = signal<FieldErrors>({});
  // Уходит ли запрос к серверу прямо сейчас. Пока он идёт, кнопка заблокирована.
  protected readonly pending = signal(false);

  protected switchTo(registering: boolean): void {
    this.registering.set(registering);
    this.errors.set({});
  }

  // Отправляет логин и пароль на сервер. Данные проверяет сервер и возвращает ошибки по полям.
  protected submit(): void {
    this.pending.set(true);
    this.errors.set({});
    const request = this.registering()
      ? this.auth.register(this.login(), this.password())
      : this.auth.login(this.login(), this.password());
    request.subscribe({
      next: () => {
        // После входа возвращаемся на страницу, с которой пришли, — или к таймеру.
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
        this.router.navigateByUrl(returnUrl?.startsWith('/') ? returnUrl : '/timer');
      },
      error: (error: HttpErrorResponse) => {
        this.pending.set(false);
        this.errors.set(fieldErrorsOf(error));
      },
    });
  }
}
