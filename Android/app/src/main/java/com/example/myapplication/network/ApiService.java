package com.example.myapplication.network;

import com.example.myapplication.model.AuthModels;
import com.example.myapplication.model.CartModels;
import com.example.myapplication.model.OrderModels;
import com.example.myapplication.model.ProductModels;
import com.example.myapplication.model.ResponseDto;

import java.util.List;

import okhttp3.MultipartBody;
import okhttp3.RequestBody;
import retrofit2.Call;
import retrofit2.http.Body;
import retrofit2.http.DELETE;
import retrofit2.http.GET;
import retrofit2.http.Multipart;
import retrofit2.http.PATCH;
import retrofit2.http.POST;
import retrofit2.http.Part;
import retrofit2.http.Path;
import retrofit2.http.PUT;

public interface ApiService {
    @GET("api/products")
    Call<ResponseDto<List<ProductModels.ProductDto>>> getProducts();

    @GET("api/products/mine")
    Call<ResponseDto<List<ProductModels.ProductDto>>> getMyProducts();

    @POST("api/auth/login")
    Call<ResponseDto<AuthModels.LoginResponse>> login(@Body AuthModels.LoginRequest request);

    @POST("api/auth/register")
    Call<ResponseDto<AuthModels.UserDto>> register(@Body AuthModels.RegisterRequest request);

    @POST("api/products")
    Call<ResponseDto<ProductModels.ProductDto>> createProduct(@Body ProductModels.ProductCreateRequest request);

        @PUT("api/products/{id}")
        Call<ResponseDto<ProductModels.ProductDto>> updateProduct(
            @Path("id") String productId,
            @Body ProductModels.ProductUpdateRequest request
        );

            @DELETE("api/products/{id}")
            Call<ResponseDto<String>> deleteProduct(@Path("id") String productId);

    @Multipart
    @POST("api/products/{id}/images")
    Call<ResponseDto<ProductModels.ProductDto>> uploadProductImage(
            @Path("id") String productId,
            @Part MultipartBody.Part file,
            @Part("name") RequestBody name
    );

    @GET("api/cart")
    Call<ResponseDto<CartModels.CartDto>> getCart();

    @POST("api/cart/items")
    Call<ResponseDto<CartModels.CartDto>> addCartItem(@Body CartModels.AddCartItemRequest request);

    @PATCH("api/cart/items/{itemId}")
    Call<ResponseDto<CartModels.CartDto>> updateCartItem(@Path("itemId") String itemId, @Body CartModels.UpdateCartItemRequest request);

    @DELETE("api/cart/items/{itemId}")
    Call<ResponseDto<String>> removeCartItem(@Path("itemId") String itemId);

    @POST("api/orders/checkout")
    Call<ResponseDto<OrderModels.CheckoutResponse>> checkout();

    @GET("api/orders/{orderId}")
    Call<ResponseDto<OrderModels.OrderDto>> getOrder(@Path("orderId") String orderId);

    @GET("api/payments/payos/{orderCode}")
    Call<ResponseDto<OrderModels.PaymentStatusData>> getPaymentStatus(@Path("orderCode") long orderCode);

    @GET("api/seller/revenue")
    Call<ResponseDto<Object>> getSellerRevenue();
}
