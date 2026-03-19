package com.example.myapplication.model;

public class AuthModels {
    public static class LoginRequest {
        public String email;
        public String password;

        public LoginRequest(String email, String password) {
            this.email = email;
            this.password = password;
        }
    }

    public static class RegisterRequest {
        public String email;
        public String password;
        public String fullName;
        public String role;
        public String phoneNumber;

        public RegisterRequest(String email, String password, String fullName, String role, String phoneNumber) {
            this.email = email;
            this.password = password;
            this.fullName = fullName;
            this.role = role;
            this.phoneNumber = phoneNumber;
        }
    }

    public static class LoginResponse {
        public String token;
        public String refreshToken;
        public UserDto user;
    }

    public static class UserDto {
        public String id;
        public String email;
        public String fullName;
        public String userRole;
        public boolean isVerified;
    }
}
