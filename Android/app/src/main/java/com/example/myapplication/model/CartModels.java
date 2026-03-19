package com.example.myapplication.model;

import java.util.List;

public class CartModels {
    public static class AddCartItemRequest {
        public String productId;
        public int quantity;

        public AddCartItemRequest(String productId, int quantity) {
            this.productId = productId;
            this.quantity = quantity;
        }
    }

    public static class UpdateCartItemRequest {
        public int quantity;

        public UpdateCartItemRequest(int quantity) {
            this.quantity = quantity;
        }
    }

    public static class CartDto {
        public String cartId;
        public List<CartItemDto> items;
        public double subtotal;
    }

    public static class CartItemDto {
        public String cartItemId;
        public String productId;
        public String title;
        public double unitPrice;
        public int quantity;
        public double lineTotal;
        public String thumbnailUrl;
    }
}
