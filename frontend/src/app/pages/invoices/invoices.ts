import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { InvoiceService, Invoice } from '../../services/invoice';

@Component({
  selector: 'app-invoices',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './invoices.html',
  styleUrls: ['./invoices.css']
})
export class Invoices implements OnInit {
  invoices: Invoice[] = [];

  newInvoice: Invoice = {
    number: 0,
    items: [
      {
        productId: 0,
        productCode: '',
        productDescription: '',
        quantity: 0
      }
    ]
  };

  message = '';
  errorMessage = '';

  constructor(private invoiceService: InvoiceService) {}

  ngOnInit(): void {
    this.loadInvoices();
  }

  loadInvoices() {
    this.invoiceService.getInvoices().subscribe({
      next: (data) => {
        this.invoices = data;
      },
      error: (err) => {
        console.error('Erro ao buscar notas:', err);
      }
    });
  }

  addItem() {
    this.newInvoice.items.push({
      productId: 0,
      productCode: '',
      productDescription: '',
      quantity: 0
    });
  }

  removeItem(index: number) {
    if (this.newInvoice.items.length > 1) {
      this.newInvoice.items.splice(index, 1);
    }
  }

  createInvoice() {
    this.message = '';
    this.errorMessage = '';

    // Remove itens completamente vazios
    const filledItems = this.newInvoice.items.filter(item =>
      item.productId > 0 ||
      item.productCode.trim() !== '' ||
      item.productDescription.trim() !== '' ||
      item.quantity > 0
    );

    // Verifica se sobrou pelo menos um produto
    if (filledItems.length === 0) {
      this.errorMessage = 'Adicione pelo menos um produto à nota.';
      return;
    }

    // Impede produtos preenchidos apenas parcialmente
    const hasInvalidItem = filledItems.some(item =>
      item.productId <= 0 ||
      item.quantity <= 0 ||
      !item.productCode.trim() ||
      !item.productDescription.trim()
    );

    if (hasInvalidItem) {
      this.errorMessage = 'Preencha corretamente todos os produtos da nota.';
      return;
    }

    // Envia somente os produtos realmente preenchidos
    this.newInvoice.items = filledItems;

    this.invoiceService.createInvoice(this.newInvoice).subscribe({
      next: () => {
        this.message = 'Nota criada com sucesso.';
        this.errorMessage = '';

        this.newInvoice = {
          number: 0,
          items: [
            {
              productId: 0,
              productCode: '',
              productDescription: '',
              quantity: 0
            }
          ]
        };

        this.loadInvoices();
        console.log(this.message);
      },

      error: (err) => {
        console.error('Erro ao criar nota:', err);
        this.errorMessage = 'Erro ao criar nota.';
        this.message = '';
      }
    });
  }

  printInvoice(id: number) {
    this.message = 'Processando impressão...';
    this.errorMessage = '';

    this.invoiceService.printInvoice(id).subscribe({
      next: () => {
        this.loadInvoices();
        this.message = 'Nota impressa com sucesso.';

        window.location.reload();
      },
      error: (err) => {
        console.error('Erro ao imprimir nota:', err);
        this.errorMessage = err?.error?.message || 'Erro ao imprimir nota.';
        this.message = '';
      }
    });
  }
}