import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ProductService, Product } from '../../services/product';

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './products.html',
  styleUrls: ['./products.css']
})
export class Products implements OnInit {
  products: Product[] = [];

  newProduct = {
    code: '',
    description: '',
    stock: 0
  };

  message = '';
  errorMessage = '';

  constructor(private productService: ProductService) {}

  ngOnInit(): void {
    this.loadProducts();
  }

  loadProducts() {
    this.productService.getProducts().subscribe({
      next: (data) => {
        console.log('Produtos recebidos:', data);
        this.products = data;
      },
      error: (err) => {
        console.error('Erro ao buscar produtos:', err);
      }
    });
  }

  createProduct() {
    this.message = '';
    this.errorMessage = '';

    this.productService.createProduct(this.newProduct).subscribe({
      next: () => {
        this.newProduct = {
          code: '',
          description: '',
          stock: 0
        };
        this.loadProducts();
        this.message = 'Produto cadastrado com sucesso.';
      },
      error: (err) => {
        console.error('Erro ao cadastrar produto:', err);
        this.errorMessage = 'Erro ao cadastrar produto.';
      }
    });
  }
}