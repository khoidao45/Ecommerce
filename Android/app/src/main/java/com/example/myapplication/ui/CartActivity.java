package com.example.myapplication.ui;

import android.content.Intent;
import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.TextView;

import androidx.appcompat.app.AppCompatActivity;

import com.example.myapplication.R;
import com.example.myapplication.data.OrderHistoryStore;
import com.example.myapplication.model.CartModels;
import com.example.myapplication.model.HistoryItem;
import com.example.myapplication.model.OrderModels;
import com.example.myapplication.model.ResponseDto;
import com.example.myapplication.network.ApiClient;
import com.example.myapplication.util.CurrencyUtils;
import com.example.myapplication.util.UiUtils;

import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

public class CartActivity extends AppCompatActivity {
    private LinearLayout cartContainer;
    private TextView tvSubtotal;
    private OrderHistoryStore orderHistoryStore;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_cart);

        cartContainer = findViewById(R.id.cartContainer);
        tvSubtotal = findViewById(R.id.tvSubtotal);
        Button btnCheckout = findViewById(R.id.btnCheckout);
        orderHistoryStore = new OrderHistoryStore(this);

        btnCheckout.setOnClickListener(v -> checkout());

        loadCart();
    }

    @Override
    protected void onResume() {
        super.onResume();
        loadCart();
    }

    private void loadCart() {
        ApiClient.getApiService(this).getCart().enqueue(new Callback<ResponseDto<CartModels.CartDto>>() {
            @Override
            public void onResponse(Call<ResponseDto<CartModels.CartDto>> call, Response<ResponseDto<CartModels.CartDto>> response) {
                ResponseDto<CartModels.CartDto> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess && body.data != null) {
                    renderCart(body.data);
                } else {
                    UiUtils.toast(CartActivity.this, UiUtils.errorMessage(body, "Cart load failed"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<CartModels.CartDto>> call, Throwable t) {
                UiUtils.toast(CartActivity.this, "Cart error: " + t.getMessage());
            }
        });
    }

    private void renderCart(CartModels.CartDto cart) {
        cartContainer.removeAllViews();
        tvSubtotal.setText("Subtotal: " + CurrencyUtils.vnd(cart.subtotal));

        if (cart.items == null || cart.items.isEmpty()) {
            TextView empty = new TextView(this);
            empty.setText("Cart trong");
            cartContainer.addView(empty);
            return;
        }

        LayoutInflater inflater = LayoutInflater.from(this);
        for (CartModels.CartItemDto item : cart.items) {
            View view = inflater.inflate(R.layout.item_cart, cartContainer, false);

            TextView tvTitle = view.findViewById(R.id.tvCartTitle);
            TextView tvPrice = view.findViewById(R.id.tvCartPrice);
            TextView tvQuantity = view.findViewById(R.id.tvQuantity);
            Button btnMinus = view.findViewById(R.id.btnMinus);
            Button btnPlus = view.findViewById(R.id.btnPlus);
            Button btnDelete = view.findViewById(R.id.btnDelete);

            tvTitle.setText(item.title);
            tvPrice.setText("Unit: " + CurrencyUtils.vnd(item.unitPrice) + " | Line: " + CurrencyUtils.vnd(item.lineTotal));
            tvQuantity.setText(String.valueOf(item.quantity));

            btnMinus.setOnClickListener(v -> updateQuantity(item, Math.max(1, item.quantity - 1)));
            btnPlus.setOnClickListener(v -> updateQuantity(item, item.quantity + 1));
            btnDelete.setOnClickListener(v -> removeItem(item.cartItemId));

            cartContainer.addView(view);
        }
    }

    private void updateQuantity(CartModels.CartItemDto item, int newQuantity) {
        CartModels.UpdateCartItemRequest request = new CartModels.UpdateCartItemRequest(newQuantity);
        ApiClient.getApiService(this).updateCartItem(item.cartItemId, request).enqueue(new Callback<ResponseDto<CartModels.CartDto>>() {
            @Override
            public void onResponse(Call<ResponseDto<CartModels.CartDto>> call, Response<ResponseDto<CartModels.CartDto>> response) {
                ResponseDto<CartModels.CartDto> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess && body.data != null) {
                    renderCart(body.data);
                } else {
                    UiUtils.toast(CartActivity.this, UiUtils.errorMessage(body, "Update quantity failed"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<CartModels.CartDto>> call, Throwable t) {
                UiUtils.toast(CartActivity.this, "Update error: " + t.getMessage());
            }
        });
    }

    private void removeItem(String itemId) {
        ApiClient.getApiService(this).removeCartItem(itemId).enqueue(new Callback<ResponseDto<String>>() {
            @Override
            public void onResponse(Call<ResponseDto<String>> call, Response<ResponseDto<String>> response) {
                ResponseDto<String> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess) {
                    loadCart();
                } else {
                    UiUtils.toast(CartActivity.this, UiUtils.errorMessage(body, "Delete item failed"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<String>> call, Throwable t) {
                UiUtils.toast(CartActivity.this, "Delete error: " + t.getMessage());
            }
        });
    }

    private void checkout() {
        ApiClient.getApiService(this).checkout().enqueue(new Callback<ResponseDto<OrderModels.CheckoutResponse>>() {
            @Override
            public void onResponse(Call<ResponseDto<OrderModels.CheckoutResponse>> call, Response<ResponseDto<OrderModels.CheckoutResponse>> response) {
                ResponseDto<OrderModels.CheckoutResponse> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess && body.data != null && body.data.order != null) {
                    OrderModels.CheckoutResponse checkout = body.data;

                    HistoryItem historyItem = new HistoryItem(
                            checkout.order.orderId,
                            checkout.order.status,
                            checkout.order.totalAmount,
                            checkout.order.createdAt,
                            checkout.orderCode,
                            checkout.checkoutUrl
                    );
                    orderHistoryStore.saveOrUpdate(historyItem);

                    if (checkout.checkoutUrl != null && !checkout.checkoutUrl.isEmpty()) {
                        Intent intent = new Intent(CartActivity.this, PayOsWebViewActivity.class);
                        intent.putExtra("orderCode", checkout.orderCode);
                        intent.putExtra("orderId", checkout.order.orderId);
                        intent.putExtra("checkoutUrl", checkout.checkoutUrl);
                        startActivity(intent);
                    } else {
                        Intent intent = new Intent(CartActivity.this, HistoryActivity.class);
                        startActivity(intent);
                    }
                } else {
                    UiUtils.toast(CartActivity.this, UiUtils.errorMessage(body, "Checkout failed"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<OrderModels.CheckoutResponse>> call, Throwable t) {
                UiUtils.toast(CartActivity.this, "Checkout error: " + t.getMessage());
            }
        });
    }
}
