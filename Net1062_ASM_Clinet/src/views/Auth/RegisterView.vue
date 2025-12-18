<script setup>
import { ref } from 'vue'
import axios from 'axios'
import { useRouter } from 'vue-router'
import { authActions } from '@/stores/auth'
    
const router = useRouter()
    
const registerData = ref({
    fullName: '',
    address: '',
    email: '',
    phone: '',
    password: '',
    confirmPassword: ''
})

const API_REGISTER_URL = '/api/Auth/register'
const API_GOOGLE_LOGIN_URL = '/api/Auth/google-login'
    
const agreedToRewards = ref(false)
const agreedToMarketing = ref(false)
    
// 🔑 HÀM XỬ LÝ ĐĂNG KÝ THƯỜNG
const handleRegister = async () => {
    if (registerData.value.password !== registerData.value.confirmPassword) {
        alert('Mật khẩu xác nhận không khớp!')
        return
    }
    
    try {
        const response = await axios.post(API_REGISTER_URL, {
            Email: registerData.value.email,
            Password: registerData.value.password,
            FullName: registerData.value.fullName,
            Address: registerData.value.address,
            Phone: registerData.value.phone
        });

        alert('Đăng ký thành công! Vui lòng đăng nhập.');
        router.push('/login');
        
    } catch (error) {
        console.error('Đăng ký thất bại:', error.response?.data || error);
        alert('Đăng ký thất bại: ' + (error.response?.data?.message || 'Email đã tồn tại hoặc lỗi server.'));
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
    
const goBack = () => {
    router.back()
}

// Loại bỏ onMounted và khởi tạo thủ công Google SDK
</script>
    
<template>
    <div class="register-page d-flex justify-content-center py-5">
        <div class="card register-form-card shadow-lg p-4">
            
            <div class="mb-3">
                <a href="#" @click.prevent="goBack" class="text-dark text-decoration-none">
                    <i class="bi bi-arrow-left me-2"></i> Trở lại
                </a>
            </div>
    
            <h2 class="text-center fw-bold mb-4">Tạo tài khoản</h2>
            
            <div class="text-center mb-3">
                <p class="small text-muted mb-2">Đăng ký nhanh bằng</p>
                <GoogleLogin 
                    :callback="handleGoogleLoginSuccess"
                    prompt
                    auto-select
                />
                <hr class="my-3">
            </div>

            <form @submit.prevent="handleRegister">
                
                <div class="mb-3">
                    <label for="fullName" class="form-label">Tên *</label>
                    <input type="text" id="fullName" class="form-control" placeholder="Nhập tên của bạn" v-model="registerData.fullName" required>
                </div>
                
                <div class="mb-3">
                    <label for="address" class="form-label">Địa chỉ *</label>
                    <input type="text" id="address" class="form-control" placeholder="Nhập địa chỉ của bạn" v-model="registerData.address" required>
                </div>
                
                <div class="mb-3">
                    <label for="phone" class="form-label">Số điện thoại *</label>
                    <div class="input-group">
                        <span class="input-group-text">+84</span>
                        <input type="tel" id="phone" class="form-control" placeholder="Nhập số điện thoại của bạn" v-model="registerData.phone" required>
                    </div>
                </div>
    
                <div class="mb-3">
                    <label for="email" class="form-label">Email *</label>
                    <input type="email" id="email" class="form-control" placeholder="Nhập địa chỉ email của bạn" v-model="registerData.email" required>
                </div>
                
                <div class="mb-3">
                    <label for="password" class="form-label">Mật khẩu *</label>
                    <input type="password" id="password" class="form-control" placeholder="Vui lòng nhập mật khẩu của bạn" v-model="registerData.password" required>
                </div>
    
                <div class="mb-4">
                    <label for="confirmPassword" class="form-label">Xác nhận mật khẩu *</label>
                    <input type="password" id="confirmPassword" class="form-control" placeholder="Nhập lại mật khẩu của bạn" v-model="registerData.confirmPassword" required>
                </div>
    
                <div class="form-check mb-3">
                    <input class="form-check-input" type="checkbox" id="agreedRewards" v-model="agreedToRewards" required>
                    <label class="form-check-label small" for="agreedRewards">
                        Tôi đồng ý tham gia **Thành viên HUT REWARDS** và chấp nhận các điều khoản, điều kiện và chính sách bảo mật của Pizza Hut Vietnam
                    </label>
                </div>
    
                <button type="submit" class="btn btn-secondary w-100 fw-bold py-2 mb-3" :disabled="!agreedToRewards">Đăng Ký</button>
            </form>
            
            <p class="text-center small">
                Đã có tài khoản? 
                <router-link to="/login" class="text-danger fw-bold text-decoration-none">Đăng nhập</router-link>
            </p>
        </div>
    </div>
</template>
    
<style scoped>
.register-page {
    min-height: 100vh;
    background-color: #f8f8f8;
}
.register-form-card {
    width: 300%;
    max-width: 500px;
    border: none;
    border-radius: 12px;
}
.btn-secondary {
    background-color: #ced4da;
    border-color: #ced4da;
    color: #6c757d;
}
.btn-secondary:not(:disabled) {
    background-color: #D21B2A;
    border-color: #D21B2A;
    color: #fff;
}
.form-check-label {
    line-height: 1.4;
}
</style>