package com.example.myapplication.ui.adapter;

import android.app.AlertDialog;
import android.content.Context;
import android.text.InputType;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.EditText;
import android.widget.ImageView;
import android.widget.TextView;

import androidx.annotation.NonNull;
import androidx.recyclerview.widget.RecyclerView;

import com.bumptech.glide.Glide;
import com.example.myapplication.R;
import com.example.myapplication.model.ProductModels;
import com.example.myapplication.util.CurrencyUtils;

import java.util.ArrayList;
import java.util.List;

public class ProductAdapter extends RecyclerView.Adapter<ProductAdapter.ProductViewHolder> {
    public interface OnAddToCartListener {
        void onAddToCart(ProductModels.ProductDto product, int quantity);
    }

    private final Context context;
    private final OnAddToCartListener onAddToCartListener;
    private final List<ProductModels.ProductDto> products = new ArrayList<>();
    private boolean customerMode;

    public ProductAdapter(Context context, OnAddToCartListener onAddToCartListener) {
        this.context = context;
        this.onAddToCartListener = onAddToCartListener;
    }

    public void submitList(List<ProductModels.ProductDto> newProducts) {
        products.clear();
        if (newProducts != null) {
            products.addAll(newProducts);
        }
        notifyDataSetChanged();
    }

    public void setCustomerMode(boolean customerMode) {
        this.customerMode = customerMode;
        notifyDataSetChanged();
    }

    @NonNull
    @Override
    public ProductViewHolder onCreateViewHolder(@NonNull ViewGroup parent, int viewType) {
        View view = LayoutInflater.from(parent.getContext()).inflate(R.layout.item_product, parent, false);
        return new ProductViewHolder(view);
    }

    @Override
    public void onBindViewHolder(@NonNull ProductViewHolder holder, int position) {
        ProductModels.ProductDto product = products.get(position);
        holder.tvTitle.setText(product.title);

        String description = product.description == null || product.description.isEmpty()
                ? "No description"
                : product.description;
        holder.tvDesc.setText(description);
        holder.tvMeta.setText("Price: " + CurrencyUtils.vnd(product.price) + " | Stock: " + product.stock);

        String imageUrl = null;
        if (product.images != null && !product.images.isEmpty() && product.images.get(0) != null) {
            imageUrl = product.images.get(0).url;
        }

        if (imageUrl != null && !imageUrl.trim().isEmpty()) {
            Glide.with(context).load(imageUrl).centerCrop().into(holder.ivProduct);
        } else {
            holder.ivProduct.setImageResource(android.R.color.transparent);
        }

        holder.btnAddToCart.setVisibility(customerMode ? View.VISIBLE : View.GONE);
        holder.btnAddToCart.setOnClickListener(v -> showQuantityDialog(product));
    }

    private void showQuantityDialog(ProductModels.ProductDto product) {
        EditText etQuantity = new EditText(context);
        etQuantity.setInputType(InputType.TYPE_CLASS_NUMBER);
        etQuantity.setHint("Quantity");
        etQuantity.setText("1");

        new AlertDialog.Builder(context)
                .setTitle("Add to cart")
                .setMessage("Nhap so luong cho " + product.title)
                .setView(etQuantity)
                .setPositiveButton("Add", (dialog, which) -> {
                    int qty = 1;
                    try {
                        qty = Integer.parseInt(etQuantity.getText().toString().trim());
                    } catch (Exception ignored) {
                    }
                    if (qty <= 0) {
                        qty = 1;
                    }
                    onAddToCartListener.onAddToCart(product, qty);
                })
                .setNegativeButton("Cancel", null)
                .show();
    }

    @Override
    public int getItemCount() {
        return products.size();
    }

    static class ProductViewHolder extends RecyclerView.ViewHolder {
        ImageView ivProduct;
        TextView tvTitle;
        TextView tvDesc;
        TextView tvMeta;
        Button btnAddToCart;

        ProductViewHolder(@NonNull View itemView) {
            super(itemView);
            ivProduct = itemView.findViewById(R.id.ivProduct);
            tvTitle = itemView.findViewById(R.id.tvProductTitle);
            tvDesc = itemView.findViewById(R.id.tvProductDesc);
            tvMeta = itemView.findViewById(R.id.tvProductMeta);
            btnAddToCart = itemView.findViewById(R.id.btnAddToCart);
        }
    }
}
