package com.example.myapplication.ui;

import android.os.Bundle;
import android.widget.Button;
import android.widget.EditText;

import androidx.appcompat.app.AppCompatActivity;

import com.example.myapplication.R;
import com.example.myapplication.data.SessionManager;
import com.example.myapplication.model.AuthModels;
import com.example.myapplication.model.ResponseDto;
import com.example.myapplication.network.ApiClient;
import com.example.myapplication.util.UiUtils;

import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

public class LoginActivity extends AppCompatActivity {
    private EditText etEmail;
    private EditText etPassword;
    private SessionManager sessionManager;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_login);

        etEmail = findViewById(R.id.etEmail);
        etPassword = findViewById(R.id.etPassword);
        Button btnSubmit = findViewById(R.id.btnSubmitLogin);
        sessionManager = new SessionManager(this);

        btnSubmit.setOnClickListener(v -> doLogin());
    }

    private void doLogin() {
        String email = etEmail.getText().toString().trim();
        String password = etPassword.getText().toString();

        if (email.isEmpty() || password.isEmpty()) {
            UiUtils.toast(this, "Nhap email va mat khau");
            return;
        }

        AuthModels.LoginRequest request = new AuthModels.LoginRequest(email, password);
        ApiClient.getApiService(this).login(request).enqueue(new Callback<ResponseDto<AuthModels.LoginResponse>>() {
            @Override
            public void onResponse(Call<ResponseDto<AuthModels.LoginResponse>> call, Response<ResponseDto<AuthModels.LoginResponse>> response) {
                ResponseDto<AuthModels.LoginResponse> body = response.body();
                if (response.isSuccessful() && body != null && body.isSuccess && body.data != null) {
                    AuthModels.LoginResponse login = body.data;
                    String role = login.user == null ? "" : login.user.userRole;
                    String fullName = login.user == null ? "" : login.user.fullName;
                    String userEmail = login.user == null ? email : login.user.email;

                    sessionManager.saveSession(login.token, login.refreshToken, role, fullName, userEmail);
                    UiUtils.toast(LoginActivity.this, "Login success");
                    setResult(RESULT_OK);
                    finish();
                } else {
                    UiUtils.toast(LoginActivity.this, UiUtils.errorMessage(body, "Login failed"));
                }
            }

            @Override
            public void onFailure(Call<ResponseDto<AuthModels.LoginResponse>> call, Throwable t) {
                UiUtils.toast(LoginActivity.this, "Login error: " + t.getMessage());
            }
        });
    }
}
