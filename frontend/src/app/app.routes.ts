
import { Routes } from '@angular/router';
import { Home } from './features/home/home';
import { Products } from './features/products/products';
import { Categories } from './features/categories/categories';
import { Login } from './features/auth/login';
import { Register } from './features/auth/register';
import { CartComponent } from './features/cart/cart';
import { CheckoutComponent } from './features/checkout/checkout';
import { OrdersComponent } from './features/orders/orders';
import { authGuard, adminGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  { path: '', component: Home },

  { path: 'cart', component: CartComponent, canActivate: [authGuard] },
  { path: 'checkout', component: CheckoutComponent, canActivate: [authGuard] },
  { path: 'orders', component: OrdersComponent, canActivate: [authGuard] },
  { path: 'orders/:orderId', component: OrdersComponent, canActivate: [authGuard] },

  { path: 'login', component: Login },
  { path: 'register', component: Register },

  { path: 'products', component: Products, canActivate: [adminGuard] },
  { path: 'categories', component: Categories, canActivate: [adminGuard] },

  { path: 'account', canActivate: [authGuard], redirectTo: '' },
  { path: '**', redirectTo: '' }
];
