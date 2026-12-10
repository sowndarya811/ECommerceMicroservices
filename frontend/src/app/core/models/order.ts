
export interface CheckoutRequest {
  deliveryAddress: string;
  paymentMethod: string;
}

export interface OrderItem {
  orderItemId: number;
  productId: number;
  productName: string;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}

export interface Order {
  orderId: number;
  userId: number;
  orderDate: string;
  totalAmount: number;
  orderStatus: string;
  deliveryAddress: string;
  paymentStatus: string;
  items: OrderItem[];
}

export interface CheckoutResponse {
  message: string;
  order: Order;
}

export interface ApiMessage {
  message: string;
}
