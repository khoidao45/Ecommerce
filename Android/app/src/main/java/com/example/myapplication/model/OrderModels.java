package com.example.myapplication.model;

import java.util.List;

public class OrderModels {
    public static class CheckoutResponse {
        public OrderDto order;
        public long orderCode;
        public String checkoutUrl;
        public double paidByWallet;
        public double remainingToPay;
        public double walletBalanceAfter;
    }

    public static class OrderDto {
        public String orderId;
        public String status;
        public double totalAmount;
        public String createdAt;
        public List<OrderItemDto> items;
    }

    public static class OrderItemDto {
        public String orderItemId;
        public String productId;
        public String productTitle;
        public double unitPrice;
        public int quantity;
        public double lineTotal;
    }

    public static class PaymentStatusData {
        public long orderCode;
        public String payosStatus;
        public String txStatus;
        public String orderStatus;
    }
}
