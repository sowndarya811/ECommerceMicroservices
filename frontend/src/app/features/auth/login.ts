import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  template: `
    <div class="auth-container">
      <h2>Login</h2>

      <form [formGroup]="loginForm" (ngSubmit)="login()">
        <label>Email</label>
        <input type="email" formControlName="email" placeholder="Enter email">

        <label>Password</label>
        <input type="password" formControlName="password" placeholder="Enter password">

        <button type="submit" [disabled]="loginForm.invalid || loading">
          {{ loading ? 'Logging in...' : 'Login' }}
        </button>
      </form>

      <p *ngIf="errorMessage" class="error">{{ errorMessage }}</p>

      <p>Don't have an account?
        <a routerLink="/register">Register</a>
      </p>
    </div>
  `,
  styles: [`
    .auth-container {
      max-width: 400px;
      margin: 50px auto;
      padding: 25px;
      border: 1px solid #ddd;
      border-radius: 10px;
    }
    label { display: block; margin-top: 15px; }
    input {
      width: 100%;
      padding: 10px;
      margin-top: 5px;
      box-sizing: border-box;
    }
    button {
      width: 100%;
      padding: 12px;
      margin-top: 20px;
      cursor: pointer;
    }
    .error { color: red; }
  `]
})
export class Login {
  private fb = inject(FormBuilder);
  private authService = inject(AuthService);
  private router = inject(Router);

  loading = false;
  errorMessage = '';

  loginForm = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required]
  });

  login(): void {
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.loading = true;
    this.errorMessage = '';

    this.authService.login({
      email: this.loginForm.value.email!,
      password: this.loginForm.value.password!
    }).subscribe({
      next: response => {
        this.loading = false;

        if (response.role === 'Admin') {
          this.router.navigate(['/products']);
        } else {
          this.router.navigate(['/']);
        }
      },
      error: error => {
        this.loading = false;
        this.errorMessage =
          error.error?.message || 'Invalid email or password.';
      }
    });
  }
}
