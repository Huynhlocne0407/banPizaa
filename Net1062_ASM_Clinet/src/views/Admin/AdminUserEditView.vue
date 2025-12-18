// src/views/AdminUserEditView.vue
<script setup>
import { ref, onMounted } from 'vue';
import axios from 'axios';
import { useRoute, useRouter } from 'vue-router';

const route = useRoute();
const router = useRouter();
const userId = ref(route.params.id);

const API_BASE_URL = '/api/User';

const userData = ref({
    FullName: '',
    Address: '',
    PhoneNumber: '',
    Status: null,
    Role: '' // Thêm Role để hiển thị (tuy nhiên Backend không cho phép cập nhật Role)
});

const isLoading = ref(true);
const isSaving = ref(false);
const roles = ref(['User', 'Admin']); 

const getAuthHeaders = () => {
    const token = localStorage.getItem('authToken');
    return { Authorization: `Bearer ${token}` };
};

const fetchUserDetails = async () => {
    isLoading.value = true;
    try {
        const response = await axios.get(`${API_BASE_URL}/${userId.value}`, {
            headers: getAuthHeaders()
        });
        const data = response.data;
        
        userData.value.FullName = data.fullName;
        userData.value.Address = data.address;
        userData.value.PhoneNumber = data.phoneNumber;
        userData.value.Status = data.status;
        userData.value.Role = data.role; // Giả định DTO trả về Role

    } catch (error) {
        console.error('Lỗi tải chi tiết người dùng:', error);
        alert('Không tìm thấy người dùng này hoặc bạn không có quyền.');
        router.push({ name: 'admin-users' });
    } finally {
        isLoading.value = false;
    }
};

const handleUpdateUser = async () => {
    if (!userData.value.FullName) {
        alert('Tên đầy đủ không được để trống.');
        return;
    }

    isSaving.value = true;
    
    // Payload chỉ chứa các trường được phép cập nhật (theo UserUpdateDto của Backend)
    const payload = {
        FullName: userData.value.FullName,
        Address: userData.value.Address,
        PhoneNumber: userData.value.PhoneNumber,
        Status: userData.value.Status
    };
    
    try {
        await axios.put(`${API_BASE_URL}/${userId.value}`, payload, {
            headers: getAuthHeaders()
        });
        
        alert('Cập nhật người dùng thành công!');
        router.push({ name: 'admin-users' });
        
    } catch (error) {
        console.error('Lỗi cập nhật người dùng:', error.response);
        let errorMsg = error.response?.data?.message || 'Cập nhật người dùng thất bại.';
        alert(errorMsg);
    } finally {
        isSaving.value = false;
    }
};

onMounted(fetchUserDetails);
</script>

<template>
    <div class="card shadow-lg p-5 user-edit-form">
        <h3 class="fw-bold text-info mb-4">Chỉnh sửa Người dùng: {{ userData.FullName.length > 7 ? userData.FullName.substring(0, 8) + "..." : userData.FullName }}</h3>

        <div v-if="isLoading" class="text-center p-5">
            <div class="spinner-border text-info" role="status"></div>
            <p class="mt-2">Đang tải chi tiết người dùng...</p>
        </div>

        <form v-else @submit.prevent="handleUpdateUser">
            
            <div class="row">
                <div class="col-md-6 mb-3">
                    <label for="fullName" class="form-label">Tên đầy đủ (*)</label>
                    <input type="text" id="fullName" class="form-control" v-model="userData.FullName" required>
                </div>
                <div class="col-md-6 mb-3">
                    <label class="form-label">Vai trò</label>
                    <input type="text" class="form-control" :value="userData.Role" readonly disabled> 
                </div>
            </div>
            
            <div class="mb-3">
                <label for="address" class="form-label">Địa chỉ</label>
                <input type="text" id="address" class="form-control" v-model="userData.Address">
            </div>

            <div class="row">
                <div class="col-md-6 mb-3">
                    <label for="phone" class="form-label">Số điện thoại</label>
                    <input type="tel" id="phone" class="form-control" v-model="userData.PhoneNumber">
                </div>
                <div class="col-md-6 mb-3">
                    <label for="status" class="form-label">Trạng thái (*)</label>
                    <select id="status" class="form-select" v-model.number="userData.Status" required>
                        <option :value="1">1 - Active</option>
                        <option :value="2">2 - Inactive</option>
                        <option :value="3">3 - Banned</option>
                    </select>
                </div>
            </div>
            
            <div class="d-flex justify-content-between mt-4">
                <button type="button" class="btn btn-outline-secondary" @click="router.push({ name: 'admin-users' })">
                    <i class="bi bi-arrow-left me-1"></i> Quay lại
                </button>
                <button type="submit" class="btn btn-info text-white" :disabled="isSaving">
                    <span v-if="isSaving" class="spinner-border spinner-border-sm me-2"></span>
                    <i v-else class="bi bi-save me-1"></i> Lưu Thay đổi
                </button>
            </div>
        </form>
    </div>
</template>

<style scoped>
.user-edit-form {
    background-color: #fff;
    border-radius: 8px;
}
</style>