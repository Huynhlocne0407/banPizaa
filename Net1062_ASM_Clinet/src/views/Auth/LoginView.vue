<script setup>
import { ref, onMounted } from 'vue'
import axios from 'axios'
import { useRouter } from 'vue-router'
import { authActions } from '@/stores/auth' 
    
const router = useRouter()
    
const loginData = ref({
    email: '',
    password: ''
})

const API_LOGIN_URL = '/api/Auth/login' 
const API_GOOGLE_LOGIN_URL = '/api/Auth/google-login'
    
// 🔑 HÀM XỬ LÝ ĐĂNG NHẬP THƯỜNG
const handleLogin = async () => {
    if (!loginData.value.email || !loginData.value.password) {
        alert('Vui lòng nhập đầy đủ Email và Mật khẩu.')
        return
    }

    try {
        const response = await axios.post(API_LOGIN_URL, {
            Email: loginData.value.email, 
            Password: loginData.value.password
        })

        const token = response.data.token
        const user = response.data.user

        authActions.setLogin(token, user) 

        alert('Đăng nhập thành công!')
        
        router.push('/') 

    } catch (error) {
        let errorMessage = 'Đã xảy ra lỗi không xác định.'
        
        if (error.response) {
            const serverResponseData = error.response.data;
            if (typeof serverResponseData === 'string') {
                errorMessage = serverResponseData;
            } else if (serverResponseData.message) {
                errorMessage = serverResponseData.message;
            } else {
                errorMessage = 'Email hoặc mật khẩu không hợp lệ.';
            }
        } else if (error.request) {
            errorMessage = 'Không thể kết nối đến máy chủ API. Kiểm tra Proxy/CORS.';
        }

        console.error('Đăng nhập thất bại:', errorMessage)
        alert('Đăng nhập thất bại: ' + errorMessage)
    }
}

// 🔑 HÀM XỬ LÝ KHI NHẬN ĐƯỢC RESPONSE TỪ VUE GOOGLE PLUGIN
const handleGoogleLoginSuccess = async (response) => {
    if (response.credential) {
        try {
            const apiResponse = await axios.post(API_GOOGLE_LOGIN_URL, { 
                idToken: response.credential 
            });
            
            const token = apiResponse.data.Token;
            const user = apiResponse.data.User;
            
            authActions.setLogin(token, user);
            alert('Đăng nhập Google thành công!');
            router.push('/');
        } catch (error) {
            console.error('Đăng nhập Google thất bại:', error.response?.data || error);
            alert('Đăng nhập Google thất bại: ' + (error.response?.data || 'Lỗi kết nối API.'));
        }
    } else {
        alert('Không nhận được thông tin đăng nhập Google.');
    }
};

// Loại bỏ onMounted và khởi tạo thủ công Google SDK
</script>
    
<template>
    <div class="login-page d-flex justify-content-center align-items-center py-5">
        <div class="card login-form-card shadow-lg p-0">
    
            <div class="header-red text-white text-center p-4 rounded-top">
                <img src="/public/Img/LogoPizzaHut.jpg" alt="Logo" class="pizza-logo mb-2">
                <h4 class="fw-bold mb-3">Đăng nhập để mở khóa <br> lợi ích tuyệt vời</h4>
                <div class="d-flex justify-content-around small">
                    <div><i class="fas fa-hand-holding-usd me-1"></i> Tận hưởng ưu đãi</div>
                    <div><i class="fas fa-gem me-1"></i> Tích lũy Hut rewards</div>
                    <div><i class="fas fa-tags me-1"></i> Dễ dàng đặt món</div>
                </div>
            </div>
    
            <div class="card-body p-4">
                <form @submit.prevent="handleLogin">
    
                    <div class="mb-3">
                        <label for="email" class="form-label small">Email</label>
                        <input type="email" id="email" class="form-control" placeholder="Vui lòng nhập email của bạn" v-model="loginData.email" required>
                    </div>
    
                    <div class="mb-4">
                        <label for="password" class="form-label small">Mật khẩu</label>
                        <input type="password" id="password" class="form-control" placeholder="Vui lòng nhập mật khẩu của bạn" v-model="loginData.password" required>
                        <div class="text-end mt-1">
                            <router-link to="/forgot-password" class="text-danger small text-decoration-none">Quên mật khẩu</router-link>
                        </div>
                    </div>
    
                    <button type="submit" class="btn btn-danger w-100 fw-bold py-2 mb-3">Đăng Nhập</button>
                </form>
                
                <div class="text-center my-3">
                    <p class="small text-muted mb-2">Hoặc tiếp tục với</p>
                    
                    <GoogleLogin 
                        :callback="handleGoogleLoginSuccess"
                        prompt
                        auto-select
                    />
                </div>

                <p class="text-center small">
                    Bạn chưa có tài khoản? 
                    <router-link to="/register" class="text-danger fw-bold text-decoration-none">Tạo tài khoản</router-link>
                </p>
            </div>
        </div>
    </div>
</template>
    
<style scoped>
.login-page {
    min-height: 100vh;
    background-color: #f8f8f8;
}
.login-form-card {
    width: 100%;
    max-width: 400px;
    border: none;
    border-radius: 12px;
    overflow: hidden;
}
.header-red {
    background-color: #D21B2A;
    background-image: url('data:image/svg+xml;utf8,<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100"><circle cx="50" cy="50" r="45" fill="none" stroke="%23bb1d2c" stroke-width="5"/><circle cx="50" cy="50" r="30" fill="none" stroke="%23bb1d2c" stroke-width="5"/></svg>'); 
    background-size: 100px 100px;
}
.pizza-logo {
    height: 30px;
    filter: brightness(2);
}
</style>