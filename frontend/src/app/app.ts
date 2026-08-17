import { Component } from '@angular/core';
import { Products } from './pages/products/products';
import { Invoices } from './pages/invoices/invoices';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [Products, Invoices],
  template: `
    <app-products></app-products>
    <hr />
    <app-invoices></app-invoices>
  `
})
export class App {}