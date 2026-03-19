package com.example.myapplication.ui;

import android.app.AlertDialog;
import android.net.Uri;
import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.widget.Button;
import android.widget.EditText;
import android.widget.TextView;

import androidx.activity.result.ActivityResultLauncher;
import androidx.activity.result.contract.ActivityResultContracts;
import androidx.appcompat.app.AppCompatActivity;
import androidx.recyclerview.widget.LinearLayoutManager;
import androidx.recyclerview.widget.RecyclerView;

import com.example.myapplication.R;
import com.example.myapplication.data.SessionManager;
import com.example.myapplication.model.ProductModels;
import com.example.myapplication.model.ResponseDto;
import com.example.myapplication.network.ApiClient;
import com.example.myapplication.ui.adapter.SellerProductAdapter;
import com.example.myapplication.util.UiUtils;
import com.google.gson.Gson;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;

import okhttp3.MediaType;
import okhttp3.MultipartBody;
import okhttp3.RequestBody;
import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

public class SellerActivity extends AppCompatActivity {
    private SessionManager sessionManager;
    private EditText etTitle;
    private EditText etDescription;
    private EditText etPrice;
    private EditText etStock;
    private TextView tvOutput;
    private SellerProductAdapter sellerProductAdapter;

    private Uri selectedImageUri;

    private final ActivityResultLauncher<String> pickImageLauncher =
            registerForActivityResult(new ActivityResultContracts.GetContent(), uri -> {
                selectedImageUri = uri;
                if (uri != null) {
                    UiUtils.toast(this, "Image selected");
                }
            });

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_seller);

        sessionManager = new SessionManager(this);
        if (!sessionManager.isSeller()) {
            UiUtils.toast(this, "Chi seller moi duoc vao man nay");
            finish();
            return;
        }

        etTitle = findViewById(R.id.etTitle);
        etDescription = findViewById(R.id.etDescription);
        etPrice = findViewById(R.id.etPrice);
        etStock = findViewById(R.id.etStock);
        tvOutput = findViewById(R.id.tvSellerOutput);
        Button btnPickImage = findViewById(R.id.btnPickImage);
        Button btnCreateProduct = findViewById(R.id.btnCreateProduct);
        Button btnRevenue = findViewById(R.id.btnRevenue);
        Button btnRefreshMyProducts = findViewById(R.id.btnRefreshMyProducts);
        RecyclerView rvMyProducts = findViewById(R.id.rvMyProducts);

        sellerProductAdapter = new SellerProductAdapter(new SellerProductAdapter.Listener() {
            @Override
            public void onUpdateProduct(ProductModels.ProductDto product) {
                showUpdateDialog(product);
            }

            @Override
            public void onDeleteProduct(ProductModels.ProductDto product) {
                confirmDeleteProduct(product.productId);
            }
        });
        rvMyProducts.setLayoutManager(new LinearLayoutManager(this));
        rvMyProducts.setAdapter(sellerProductAdapter);

        btnPickImage.setOnClickListener(v -> pickImageLauncher.launch("image/*"));
        btnCreateProduct.setOnClickListener(v -> createProduct());
        btnRevenue.setOnClickListener(v -> loadRevenue());
        btnRefreshMyProducts.setOnClickListener(v -> loadMyProducts());

        loadMyProducts();
    }

    private void createProduct() {
        FormData formData = parseFormData();
        if (formData == null) {
            return;
        }

        ProductModels.ProductCreateRequest request = new ProductModels.ProductCreateRequest(
                formData.title,
                formData.description,
                formData.price,
                formData.stock
        );
        ApiClient.getApiService(this).createProduct(request).enqueue(new Callback<ResponseDto<ProductModels.ProductDto>>() {
            @Override
            public void onResponse(Call<ResponseDto<ProductModels.ProductDto>> call, Response<ResponseDto<ProductModels.ProductDto>> response) {
                ResponseDto<ProductModels.ProductDto> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess && body.data != null) {
                    ProductModels.ProductDto product = body.data;
                    tvOutput.setText("Created product: " + product.productId);
                    loadMyProducts();

                    if (selectedImageUri != null) {
                        uploadImage(product.productId, selectedImageUri);
                    } else {
                        UiUtils.toast(SellerActivity.this, "Create success");
                    }
                } else {
                    UiUtils.toast(SellerActivity.this, UiUtils.errorMessage(body, "Create product failed"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<ProductModels.ProductDto>> call, Throwable t) {
                UiUtils.toast(SellerActivity.this, "Create error: " + t.getMessage());
            }
        });
    }

    private void confirmDeleteProduct(String productId) {

        new AlertDialog.Builder(this)
                .setTitle("Delete product")
                .setMessage("Ban chac chan muon xoa product nay?")
                .setPositiveButton("Delete", (dialog, which) -> deleteProduct(productId))
                .setNegativeButton("Cancel", null)
                .show();
    }

    private void showUpdateDialog(ProductModels.ProductDto product) {
        View view = LayoutInflater.from(this).inflate(R.layout.dialog_update_product, null);
        EditText etDialogTitle = view.findViewById(R.id.etDialogTitle);
        EditText etDialogDescription = view.findViewById(R.id.etDialogDescription);
        EditText etDialogPrice = view.findViewById(R.id.etDialogPrice);
        EditText etDialogStock = view.findViewById(R.id.etDialogStock);

        etDialogTitle.setText(product.title);
        etDialogDescription.setText(product.description == null ? "" : product.description);
        etDialogPrice.setText(String.valueOf(product.price));
        etDialogStock.setText(String.valueOf(product.stock));

        new AlertDialog.Builder(this)
                .setTitle("Update product")
                .setView(view)
                .setPositiveButton("Save", (dialog, which) -> {
                    String title = etDialogTitle.getText().toString().trim();
                    String description = etDialogDescription.getText().toString().trim();
                    String priceRaw = etDialogPrice.getText().toString().trim();
                    String stockRaw = etDialogStock.getText().toString().trim();

                    if (title.isEmpty() || priceRaw.isEmpty() || stockRaw.isEmpty()) {
                        UiUtils.toast(SellerActivity.this, "Nhap title, price, stock");
                        return;
                    }

                    double price;
                    int stock;
                    try {
                        price = Double.parseDouble(priceRaw);
                        stock = Integer.parseInt(stockRaw);
                    } catch (Exception ex) {
                        UiUtils.toast(SellerActivity.this, "Price/stock khong hop le");
                        return;
                    }

                    ProductModels.ProductUpdateRequest request = new ProductModels.ProductUpdateRequest(
                            title,
                            description,
                            price,
                            stock
                    );
                    ApiClient.getApiService(this).updateProduct(product.productId, request)
                            .enqueue(new Callback<ResponseDto<ProductModels.ProductDto>>() {
                                @Override
                                public void onResponse(Call<ResponseDto<ProductModels.ProductDto>> call, Response<ResponseDto<ProductModels.ProductDto>> response) {
                                    ResponseDto<ProductModels.ProductDto> body = response.body();
                                    if (response.isSuccessful() && body != null && body.isSuccess && body.data != null) {
                                        tvOutput.setText("Updated product: " + body.data.productId);
                                        UiUtils.toast(SellerActivity.this, "Update success");
                                        loadMyProducts();
                                    } else {
                                        UiUtils.toast(SellerActivity.this, UiUtils.errorMessage(body, "Update product failed"));
                                    }
                                }

                                @Override
                                public void onFailure(Call<ResponseDto<ProductModels.ProductDto>> call, Throwable t) {
                                    UiUtils.toast(SellerActivity.this, "Update error: " + t.getMessage());
                                }
                            });
                })
                .setNegativeButton("Cancel", null)
                .show();
    }

    private void deleteProduct(String productId) {
        ApiClient.getApiService(this).deleteProduct(productId)
                .enqueue(new Callback<ResponseDto<String>>() {
                    @Override
                    public void onResponse(Call<ResponseDto<String>> call, Response<ResponseDto<String>> response) {
                        ResponseDto<String> body = response.body();
                        if (response.isSuccessful() && body != null && body.isSuccess) {
                            tvOutput.setText("Deleted product: " + productId);
                            UiUtils.toast(SellerActivity.this, "Delete success");
                            loadMyProducts();
                        } else {
                            UiUtils.toast(SellerActivity.this, UiUtils.errorMessage(body, "Delete product failed"));
                        }
                    }

                    @Override
                    public void onFailure(Call<ResponseDto<String>> call, Throwable t) {
                        UiUtils.toast(SellerActivity.this, "Delete error: " + t.getMessage());
                    }
                });
    }

    private FormData parseFormData() {
        String title = etTitle.getText().toString().trim();
        String desc = etDescription.getText().toString().trim();
        String priceRaw = etPrice.getText().toString().trim();
        String stockRaw = etStock.getText().toString().trim();

        if (title.isEmpty() || priceRaw.isEmpty() || stockRaw.isEmpty()) {
            UiUtils.toast(this, "Nhap title, price, stock");
            return null;
        }

        double price;
        int stock;
        try {
            price = Double.parseDouble(priceRaw);
            stock = Integer.parseInt(stockRaw);
        } catch (Exception e) {
            UiUtils.toast(this, "Price/stock khong hop le");
            return null;
        }

        return new FormData(title, desc, price, stock);
    }

    private static class FormData {
        final String title;
        final String description;
        final double price;
        final int stock;

        FormData(String title, String description, double price, int stock) {
            this.title = title;
            this.description = description;
            this.price = price;
            this.stock = stock;
        }
    }

    private void uploadImage(String productId, Uri imageUri) {
        try {
            InputStream inputStream = getContentResolver().openInputStream(imageUri);
            if (inputStream == null) {
                UiUtils.toast(this, "Cannot read selected image");
                return;
            }

            ByteArrayOutputStream buffer = new ByteArrayOutputStream();
            byte[] chunk = new byte[4096];
            int n;
            while ((n = inputStream.read(chunk)) > 0) {
                buffer.write(chunk, 0, n);
            }
            byte[] bytes = buffer.toByteArray();
            inputStream.close();
            if (bytes.length == 0) {
                UiUtils.toast(this, "Image is empty");
                return;
            }

            RequestBody requestFile = RequestBody.create(bytes, MediaType.parse("image/*"));
            MultipartBody.Part body = MultipartBody.Part.createFormData("file", "product.jpg", requestFile);
            RequestBody namePart = RequestBody.create("product-image", MediaType.parse("text/plain"));

            ApiClient.getApiService(this).uploadProductImage(productId, body, namePart)
                    .enqueue(new Callback<ResponseDto<ProductModels.ProductDto>>() {
                        @Override
                        public void onResponse(Call<ResponseDto<ProductModels.ProductDto>> call, Response<ResponseDto<ProductModels.ProductDto>> response) {
                            ResponseDto<ProductModels.ProductDto> body = response.body();
                            if (response.isSuccessful() && body != null && body.isSuccess) {
                                UiUtils.toast(SellerActivity.this, "Image uploaded");
                            } else {
                                UiUtils.toast(SellerActivity.this, UiUtils.errorMessage(body, "Upload image failed"));
                            }
                        }

                        @Override
                        public void onFailure(Call<ResponseDto<ProductModels.ProductDto>> call, Throwable t) {
                            UiUtils.toast(SellerActivity.this, "Upload error: " + t.getMessage());
                        }
                    });
        } catch (Exception e) {
            UiUtils.toast(this, "Upload exception: " + e.getMessage());
        }
    }

    private void loadRevenue() {
        ApiClient.getApiService(this).getSellerRevenue().enqueue(new Callback<ResponseDto<Object>>() {
            @Override
            public void onResponse(Call<ResponseDto<Object>> call, Response<ResponseDto<Object>> response) {
                ResponseDto<Object> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess) {
                    tvOutput.setText(new Gson().toJson(body.data));
                } else {
                    tvOutput.setText(UiUtils.errorMessage(body, "Revenue API not available"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<Object>> call, Throwable t) {
                tvOutput.setText("Revenue error: " + t.getMessage());
            }
        });
    }

    private void loadMyProducts() {
        ApiClient.getApiService(this).getMyProducts().enqueue(new Callback<ResponseDto<java.util.List<ProductModels.ProductDto>>>() {
            @Override
            public void onResponse(Call<ResponseDto<java.util.List<ProductModels.ProductDto>>> call, Response<ResponseDto<java.util.List<ProductModels.ProductDto>>> response) {
                ResponseDto<java.util.List<ProductModels.ProductDto>> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess && body.data != null) {
                    sellerProductAdapter.submitList(body.data);
                } else {
                    sellerProductAdapter.submitList(new java.util.ArrayList<>());
                    UiUtils.toast(SellerActivity.this, UiUtils.errorMessage(body, "Cannot load my products"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<java.util.List<ProductModels.ProductDto>>> call, Throwable t) {
                sellerProductAdapter.submitList(new java.util.ArrayList<>());
                UiUtils.toast(SellerActivity.this, "Load my products error: " + t.getMessage());
            }
        });
    }
}
