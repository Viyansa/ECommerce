import { CommonModule, CurrencyPipe } from '@angular/common';
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { Product } from '../../core/models/ecommerce.models';

@Component({
  selector: 'app-product-card',
  standalone: true,
  imports: [CommonModule, CurrencyPipe],
  templateUrl: './product-card.component.html',
  styleUrl: './product-card.component.css',
})
export class ProductCardComponent {
  @Input({ required: true }) product!: Product;
  @Input() categoryName = 'Uncategorized';
  @Input() adminActions = false;

  @Output() viewDetails = new EventEmitter<number>();
  @Output() edit = new EventEmitter<Product>();
  @Output() remove = new EventEmitter<number>();
}
