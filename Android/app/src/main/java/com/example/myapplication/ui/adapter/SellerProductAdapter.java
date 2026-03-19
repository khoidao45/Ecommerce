package com.example.myapplication.ui.adapter;

import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.TextView;

import androidx.annotation.NonNull;
import androidx.recyclerview.widget.RecyclerView;

import com.example.myapplication.R;
import com.example.myapplication.model.ProductModels;
import com.example.myapplication.util.CurrencyUtils;

import java.util.ArrayList;
import java.util.List;

public class SellerProductAdapter extends RecyclerView.Adapter<SellerProductAdapter.SellerProductViewHolder> {
    public interface Listener {
        void onUpdateProduct(ProductModels.ProductDto product);

        void onDeleteProduct(ProductModels.ProductDto product);
    }

    private final List<ProductModels.ProductDto> items = new ArrayList<>();
    private final Listener listener;

    public SellerProductAdapter(Listener listener) {
        this.listener = listener;
    }

    public void submitList(List<ProductModels.ProductDto> products) {
        items.clear();
        if (products != null) {
            items.addAll(products);
        }
        notifyDataSetChanged();
    }

    @NonNull
    @Override
    public SellerProductViewHolder onCreateViewHolder(@NonNull ViewGroup parent, int viewType) {
        View view = LayoutInflater.from(parent.getContext()).inflate(R.layout.item_seller_product, parent, false);
        return new SellerProductViewHolder(view);
    }

    @Override
    public void onBindViewHolder(@NonNull SellerProductViewHolder holder, int position) {
        ProductModels.ProductDto product = items.get(position);

        holder.tvTitle.setText(product.title);
        holder.tvId.setText("ID: " + product.productId);
        holder.tvMeta.setText("Price: " + CurrencyUtils.vnd(product.price) + " | Stock: " + product.stock);

        holder.btnUpdate.setOnClickListener(v -> listener.onUpdateProduct(product));
        holder.btnDelete.setOnClickListener(v -> listener.onDeleteProduct(product));
    }

    @Override
    public int getItemCount() {
        return items.size();
    }

    static class SellerProductViewHolder extends RecyclerView.ViewHolder {
        TextView tvTitle;
        TextView tvId;
        TextView tvMeta;
        Button btnUpdate;
        Button btnDelete;

        SellerProductViewHolder(@NonNull View itemView) {
            super(itemView);
            tvTitle = itemView.findViewById(R.id.tvSellerProductTitle);
            tvId = itemView.findViewById(R.id.tvSellerProductId);
            tvMeta = itemView.findViewById(R.id.tvSellerProductMeta);
            btnUpdate = itemView.findViewById(R.id.btnUpdateFromList);
            btnDelete = itemView.findViewById(R.id.btnDeleteFromList);
        }
    }
}
