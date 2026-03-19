package com.example.myapplication.ui;

import android.os.Bundle;
import android.widget.Button;
import android.widget.EditText;
import android.widget.RadioButton;

import androidx.appcompat.app.AppCompatActivity;

import com.example.myapplication.R;
import com.example.myapplication.model.AuthModels;
import com.example.myapplication.model.ResponseDto;
import com.example.myapplication.network.ApiClient;
import com.example.myapplication.util.UiUtils;

import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

public class RegisterActivity extends AppCompatActivity {
    private EditText etEmail;
    private EditText etPassword;
    private EditText etFullName;
    private EditText etPhone;
    private RadioButton rbCustomer;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_register);

        etEmail = findViewById(R.id.etEmail);
        etPassword = findViewById(R.id.etPassword);
        etFullName = findViewById(R.id.etFullName);
        etPhone = findViewById(R.id.etPhone);
        rbCustomer = findViewById(R.id.rbCustomer);
        Button btnSubmit = findViewById(R.id.btnSubmitRegister);

        btnSubmit.setOnClickListener(v -> doRegister());
    }

    private void doRegister() {
        String email = etEmail.getText().toString().trim();
        String password = etPassword.getText().toString();
        String fullName = etFullName.getText().toString().trim();
        String phone = etPhone.getText().toString().trim();
        String role = rbCustomer.isChecked() ? "Customer" : "Seller";

        if (email.isEmpty() || password.isEmpty() || fullName.isEmpty()) {
            UiUtils.toast(this, "Nhap day du thong tin bat buoc");
            return;
        }

        AuthModels.RegisterRequest request = new AuthModels.RegisterRequest(email, password, fullName, role, phone);

        ApiClient.getApiService(this).register(request).enqueue(new Callback<ResponseDto<AuthModels.UserDto>>() {
            @Override
            public void onResponse(Call<ResponseDto<AuthModels.UserDto>> call, Response<ResponseDto<AuthModels.UserDto>> response) {
                ResponseDto<AuthModels.UserDto> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess) {
                    UiUtils.toast(RegisterActivity.this, "Register success. Please login.");
                    setResult(RESULT_OK);
                    finish();
                } else {
                    UiUtils.toast(RegisterActivity.this, UiUtils.errorMessage(body, "Register failed"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<AuthModels.UserDto>> call, Throwable t) {
                UiUtils.toast(RegisterActivity.this, "Register error: " + t.getMessage());
            }
        });
    }
}
