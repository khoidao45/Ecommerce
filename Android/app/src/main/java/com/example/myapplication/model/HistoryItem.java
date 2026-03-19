package com.example.myapplication.model;

public class HistoryItem {
    public String orderId;
    public String status;
    public double totalAmount;
    public String createdAt;
    public long orderCode;
    public String checkoutUrl;

    public HistoryItem(String orderId, String status, double totalAmount, String createdAt, long orderCode, String checkoutUrl) {
        this.orderId = orderId;
        this.status = status;
        this.totalAmount = totalAmount;
        this.createdAt = createdAt;
        this.orderCode = orderCode;
        this.checkoutUrl = checkoutUrl;
    }
}
