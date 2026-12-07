export interface Category {
  categoryId: number;
  categoryName: string;
}

export interface CategoryRequest {
  categoryName: string;
}

export interface Product {
  productId: number;
  productName: string;
  price: number;
  stock: number;
  categoryId: number;
}

export interface ProductRequest {
  productName: string;
  price: number;
  stock: number;
  categoryId: number;
}

export interface Customer {
  customerId: number;
  customerName: string;
  email: string;
}

export interface CustomerRequest {
  customerName: string;
  email: string;
}

export interface Order {
  orderId: number;
  orderDate: string;
  customerId: number;
}

export interface OrderRequest {
  orderDate: string;
  customerId: number;
}

export interface OrderItem {
  orderItemId: number;
  quantity: number;
  unitPrice: number;
  orderId: number;
  productId: number;
}

export interface OrderItemRequest {
  quantity: number;
  unitPrice: number;
  orderId: number;
  productId: number;
}
