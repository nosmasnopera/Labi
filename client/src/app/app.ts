import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './services/auth.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
})
export class App {
  // Вошедший пользователь: его логин показан в шапке, а его токен попадает в запросы к API.
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  // Закончить работу и открыть страницу входа.
  protected logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
