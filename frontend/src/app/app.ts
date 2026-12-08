import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { TokenService } from './core/services/token.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  private tokenService = inject(TokenService);
  private router = inject(Router);

  get isLoggedIn(): boolean {
    return this.tokenService.isLoggedIn();
  }

  get role(): string | null {
    return this.tokenService.getRole();
  }

  get fullName(): string {
    return this.tokenService.getUser()?.fullName ?? '';
  }

  logout(): void {
    this.tokenService.clear();
    this.router.navigate(['/login']);
  }
}
