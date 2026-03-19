package com.example.myapplication.model;

import java.util.List;

public class ProductModels {
    public static class ProductCreateRequest {
        public String title;
        public String description;
        public double price;
        public int stock;

        public ProductCreateRequest(String title, String description, double price, int stock) {
            this.title = title;
            this.description = description;
            this.price = price;
            this.stock = stock;
        }
    }

    public static class ProductUpdateRequest {
        public String title;
        public String description;
        public double price;
        public int stock;

        public ProductUpdateRequest(String title, String description, double price, int stock) {
            this.title = title;
            this.description = description;
            this.price = price;
            this.stock = stock;
        }
    }

    public static class ProductDto {
        public String productId;
        public String title;
        public String description;
        public double price;
        public int stock;
        public String status;
        public List<ProductImageDto> images;
    }

    public static class ProductImageDto {
        public String productImageId;
        public String url;
        public int sortOrder;
    }
}
