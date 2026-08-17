import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface InvoiceItem {
  id?: number;
  invoiceId?: number;
  productId: number;
  productCode: string;
  productDescription: string;
  quantity: number;
}

export interface Invoice {
  id?: number;
  number: number;
  status?: string;
  items: InvoiceItem[];
}

@Injectable({
  providedIn: 'root'
})
export class InvoiceService {
  private apiUrl = 'http://localhost:5133/api/Invoices';

  constructor(private http: HttpClient) {}

  getInvoices(): Observable<Invoice[]> {
    return this.http.get<Invoice[]>(this.apiUrl);
  }

  createInvoice(invoice: Invoice) {
    return this.http.post<Invoice>(this.apiUrl, invoice);
  }

  printInvoice(id: number) {
    return this.http.post(`${this.apiUrl}/${id}/print`, {});
  }
}