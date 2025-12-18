// src/views/AdminUserCreateView.vue
<script setup>
import { ref } from 'vue';
import axios from 'axios';
import { useRouter } from 'vue-router';

const router = useRouter();
const API_BASE_URL = '/api/User';

const userCreateData = ref({
    Email: '',
    Password: '',
    FullName: '',
    Address: '',
    Phone: '',
    Role: 'User', // Mặc định là User
    Status: 1 // Mặc định là Active (Giả định 1 là Active)
});

const isSaving = ref(false);
const roles = ref(['User', 'Admin']); // Danh sách roles có thể chọn

const getAuthHeaders = () => {
    const token = localStorage.getItem('authToken');
    return { Authorization: `Bearer ${token}` };
};

const handleCreateUser = async () => {
    // Thêm kiểm tra validation cơ bản
    if (!userCreateData.value.Email || !userCreateData.value.Password || !userCreateData.value.FullName) {
        alert('Vui lòng nhập đầy đủ Email, Mật khẩu và Tên.');
        return;
    }

    isSaving.value = true;
    
    try {
        await axios.post(API_BASE_URL, userCreateData.value, {
            headers: getAuthHeaders()
        });

        alert('Tạo người dùng mới thành công!');
        router.push({ name: 'admin-users' });
        
    } catch (error) {
        console.error('Lỗi tạo người dùng:', error.response);
        let errorMsg = 'Tạo người dùng thất bại. ';
        if (error.response?.data?.errors) {
            errorMsg += Object.values(error.response.data.errors).flat().join('; ');
        } else if (error.response?.data) {
            errorMsg += error.response.data;
        }
        alert(errorMsg);
    } finally {
        isSaving.value = false;
    }
};
</script>

<template>
    <div class="card shadow-lg p-5 user-create-form">
        <h3 class="fw-bold text-success mb-4"><i class="bi bi-person-plus-fill me-2"></i> Thêm Người dùng mới</h3>
        
        <form @submit.prevent="handleCreateUser">
            
            <div class="row">
                <div class="col-md-6 mb-3">
                    <label for="email" class="form-label">Email (*)</label>
                    <input type="email" id="email" class="form-control" v-model="userCreateData.Email" required>
                </div>
                <div class="col-md-6 mb-3">
                    <label for="password" class="form-label">Mật khẩu (*)</label>
                    <input type="password" id="password" class="form-control" v-model="userCreateData.Password" required>
                </div>
            </div>

            <div class="row">
                <div class="col-md-6 mb-3">
                    <label for="fullName" class="form-label">Tên đầy đủ (*)</label>
                    <input type="text" id="fullName" class="form-control" v-model="userCreateData.FullName" required>
                </div>
                <div class="col-md-6 mb-3">
                    <label for="phone" class="form-label">Số điện thoại</label>
                    <input type="tel" id="phone" class="form-control" v-model="userCreateData.Phone">
                </div>
            </div>
            
            <div class="mb-3">
                <label for="address" class="form-label">Địa chỉ</label>
                <input type="text" id="address" class="form-control" v-model="userCreateData.Address">
            </div>

            <div class="row">
                 <div class="col-md-6 mb-3">
                    <label for="role" class="form-label">Vai trò</label>
                    <select id="role" class="form-select" v-model="userCreateData.Role">
                        <option v-for="role in roles" :key="role" :value="role">{{ role }}</option>
                    </select>
                </div>
                <div class="col-md-6 mb-3">
                    <label for="status" class="form-label">Trạng thái</label>
                    <select id="status" class="form-select" v-model.number="userCreateData.Status">
                        <option :value="1">1 - Active</option>
                        <option :value="2">2 - Inactive</option>
                        <option :value="3">3 - Banned</option>
                    </select>
                </div>
            </div>
            
            <div class="d-flex justify-content-between mt-4">
                <button type="button" class="btn btn-outline-secondary" @click="router.push({ name: 'admin-users' })">
                    <i class="bi bi-arrow-left me-1"></i> Hủy
                </button>
                <button type="submit" class="btn btn-success" :disabled="isSaving">
                    <span v-if="isSaving" class="spinner-border spinner-border-sm me-2"></span>
                    <i v-else class="bi bi-save me-1"></i> Tạo Tài khoản
                </button>
            </div>
        </form>
    </div>
</template>

<style scoped>
.user-create-form {
    background-color: #fff;
    border-radius: 8px;
}
</style>