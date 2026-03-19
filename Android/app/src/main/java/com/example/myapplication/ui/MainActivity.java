package com.example.myapplication.ui;

import android.content.Intent;
import android.os.Bundle;
import android.view.View;
import android.widget.Button;
import android.widget.TextView;

import androidx.appcompat.app.AppCompatActivity;
import androidx.recyclerview.widget.LinearLayoutManager;
import androidx.recyclerview.widget.RecyclerView;

import com.example.myapplication.R;
import com.example.myapplication.data.SessionManager;
import com.example.myapplication.model.CartModels;
import com.example.myapplication.model.ProductModels;
import com.example.myapplication.model.ResponseDto;
import com.example.myapplication.network.ApiClient;
import com.example.myapplication.ui.adapter.ProductAdapter;
import com.example.myapplication.util.UiUtils;

import java.util.ArrayList;
import java.util.List;

import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

public class MainActivity extends AppCompatActivity {
    private static final int PAGE_SIZE = 6;

    private SessionManager sessionManager;
    private RecyclerView rvProducts;
    private ProductAdapter productAdapter;
    private TextView tvWelcome;
    private TextView tvPageInfo;
    private Button btnPrevPage;
    private Button btnNextPage;
    private Button btnLogin;
    private Button btnRegister;
    private Button btnCart;
    private Button btnSeller;
    private Button btnHistory;
    private Button btnLogout;

    private final List<ProductModels.ProductDto> allProducts = new ArrayList<>();
    private int currentPage = 1;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_main);

        sessionManager = new SessionManager(this);
        rvProducts = findViewById(R.id.rvProducts);
        tvWelcome = findViewById(R.id.tvWelcome);
        tvPageInfo = findViewById(R.id.tvPageInfo);
        btnPrevPage = findViewById(R.id.btnPrevPage);
        btnNextPage = findViewById(R.id.btnNextPage);
        btnLogin = findViewById(R.id.btnLogin);
        btnRegister = findViewById(R.id.btnRegister);
        btnCart = findViewById(R.id.btnCart);
        btnSeller = findViewById(R.id.btnSeller);
        btnHistory = findViewById(R.id.btnHistory);
        btnLogout = findViewById(R.id.btnLogout);
        Button btnRefresh = findViewById(R.id.btnRefreshProducts);

        productAdapter = new ProductAdapter(this, (product, quantity) -> addToCart(product.productId, quantity));
        rvProducts.setLayoutManager(new LinearLayoutManager(this));
        rvProducts.setAdapter(productAdapter);

        btnLogin.setOnClickListener(v -> startActivity(new Intent(this, LoginActivity.class)));
        btnRegister.setOnClickListener(v -> startActivity(new Intent(this, RegisterActivity.class)));
        btnCart.setOnClickListener(v -> startActivity(new Intent(this, CartActivity.class)));
        btnSeller.setOnClickListener(v -> startActivity(new Intent(this, SellerActivity.class)));
        btnHistory.setOnClickListener(v -> startActivity(new Intent(this, HistoryActivity.class)));
        btnLogout.setOnClickListener(v -> {
            sessionManager.clearSession();
            updateHeader();
            UiUtils.toast(this, "Logged out");
        });
        btnRefresh.setOnClickListener(v -> loadProducts());

        btnPrevPage.setOnClickListener(v -> {
            if (currentPage > 1) {
                currentPage--;
                renderCurrentPage();
            }
        });

        btnNextPage.setOnClickListener(v -> {
            int totalPage = totalPages();
            if (currentPage < totalPage) {
                currentPage++;
                renderCurrentPage();
            }
        });
    }

    @Override
    protected void onResume() {
        super.onResume();
        updateHeader();
        loadProducts();
    }

    private void updateHeader() {
        String role = sessionManager.getRole();
        if (sessionManager.isLoggedIn()) {
            tvWelcome.setText("Welcome " + sessionManager.getFullName() + " (" + role + ")");
        } else {
            tvWelcome.setText("Ecommerce Home");
        }

        btnLogin.setVisibility(sessionManager.isLoggedIn() ? View.GONE : View.VISIBLE);
        btnRegister.setVisibility(sessionManager.isLoggedIn() ? View.GONE : View.VISIBLE);
        btnLogout.setVisibility(sessionManager.isLoggedIn() ? View.VISIBLE : View.GONE);
        btnCart.setVisibility(sessionManager.isCustomer() ? View.VISIBLE : View.GONE);
        btnSeller.setVisibility(sessionManager.isSeller() ? View.VISIBLE : View.GONE);
        productAdapter.setCustomerMode(sessionManager.isCustomer());
    }

    private void loadProducts() {
        ApiClient.getApiService(this).getProducts().enqueue(new Callback<ResponseDto<List<ProductModels.ProductDto>>>() {
            @Override
            public void onResponse(Call<ResponseDto<List<ProductModels.ProductDto>>> call, Response<ResponseDto<List<ProductModels.ProductDto>>> response) {
                ResponseDto<List<ProductModels.ProductDto>> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess && body.data != null) {
                    allProducts.clear();
                    allProducts.addAll(body.data);
                    currentPage = 1;
                    renderCurrentPage();
                } else {
                    UiUtils.toast(MainActivity.this, UiUtils.errorMessage(body, "Khong load duoc san pham"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<List<ProductModels.ProductDto>>> call, Throwable t) {
                UiUtils.toast(MainActivity.this, "Load products error: " + t.getMessage());
            }
        });
    }

    private void renderCurrentPage() {
        int totalPage = totalPages();
        if (currentPage > totalPage) {
            currentPage = totalPage;
        }

        if (allProducts.isEmpty()) {
            productAdapter.submitList(new ArrayList<>());
            tvPageInfo.setText("Page 0/0");
            btnPrevPage.setEnabled(false);
            btnNextPage.setEnabled(false);
            return;
        }

        int fromIndex = (currentPage - 1) * PAGE_SIZE;
        int toIndex = Math.min(fromIndex + PAGE_SIZE, allProducts.size());
        List<ProductModels.ProductDto> pageItems = new ArrayList<>(allProducts.subList(fromIndex, toIndex));

        productAdapter.submitList(pageItems);
        tvPageInfo.setText("Page " + currentPage + "/" + totalPage + " • " + allProducts.size() + " items");
        btnPrevPage.setEnabled(currentPage > 1);
        btnNextPage.setEnabled(currentPage < totalPage);
    }

    private int totalPages() {
        if (allProducts.isEmpty()) {
            return 1;
        }
        return (int) Math.ceil(allProducts.size() / (double) PAGE_SIZE);
    }

    private void addToCart(String productId, int quantity) {
        if (!sessionManager.isCustomer()) {
            UiUtils.toast(this, "Chi customer moi add cart duoc");
            return;
        }

        CartModels.AddCartItemRequest request = new CartModels.AddCartItemRequest(productId, quantity);
        ApiClient.getApiService(this).addCartItem(request).enqueue(new Callback<ResponseDto<CartModels.CartDto>>() {
            @Override
            public void onResponse(Call<ResponseDto<CartModels.CartDto>> call, Response<ResponseDto<CartModels.CartDto>> response) {
                ResponseDto<CartModels.CartDto> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess) {
                    UiUtils.toast(MainActivity.this, "Da them vao cart");
                } else {
                    UiUtils.toast(MainActivity.this, UiUtils.errorMessage(body, "Add cart failed"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<CartModels.CartDto>> call, Throwable t) {
                UiUtils.toast(MainActivity.this, "Cart error: " + t.getMessage());
            }
        });
    }
}
