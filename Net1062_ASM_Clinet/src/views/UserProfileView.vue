<script setup>
import { ref, onMounted, computed } from 'vue';
import axios from 'axios';
import { useRouter } from 'vue-router';
import { authActions, authGetters } from '@/stores/auth';

const router = useRouter();
const API_BASE_URL = 'https://localhost:7119'; 
const API_PROFILE_URL = `${API_BASE_URL}/api/User/profile`;

// --- PROFILE STATE ---
const profile = ref({
    fullName: '',
    email: '',
    address: '',
    phoneNumber: '',
    role: authGetters.userRole.value, // Lấy từ store để hiển thị
    createdAt: authGetters.user.value?.createdAt || 'N/A'
});

// 🔑 Khai báo state để lưu trữ dữ liệu gốc trước khi chỉnh sửa
const originalProfile = ref({}); 

const isEditing = ref(false);
const isLoading = ref(false);
const isSaving = ref(false);

// Lấy thông tin từ Store
const token = computed(() => authGetters.token.value);
const isAuthenticated = computed(() => authGetters.isAuthenticated.value);
const userInitials = computed(() => {
    const name = profile.value.fullName || 'User';
    return name.split(' ').map(n => n[0]).join('').toUpperCase().substring(0, 2);
});

// 1. Tải dữ liệu Profile
const fetchProfile = async () => {
    if (!isAuthenticated.value) {
        router.push('/login');
        return;
    }

    try {
        isLoading.value = true;
        const response = await axios.get(API_PROFILE_URL, {
            headers: { Authorization: `Bearer ${token.value}` }
        });
        
        const data = response.data;
        
        // Gán dữ liệu cho Profile hiện tại
        profile.value.fullName = data.fullName;
        profile.value.email = data.email;
        profile.value.address = data.address;
        profile.value.phoneNumber = data.phoneNumber;
        
        // 🔑 LƯU DỮ LIỆU GỐC
        originalProfile.value = { ...data };

    } catch (error) {
        console.error('Lỗi tải Profile:', error);
        if (error.response?.status === 401) {
            authActions.setLogout();
            router.push('/login');
        }
    } finally {
        isLoading.value = false;
    }
};

// 🔑 LOGIC MỚI: Kích hoạt chế độ chỉnh sửa
const startEditing = () => {
    // Khôi phục lại dữ liệu từ bản gốc (đảm bảo không chỉnh sửa trên dữ liệu cũ)
    profile.value.fullName = originalProfile.value.fullName;
    profile.value.address = originalProfile.value.address;
    profile.value.phoneNumber = originalProfile.value.phoneNumber;
    isEditing.value = true;
};

// 🔑 LOGIC MỚI: Hủy chỉnh sửa
const cancelEditing = () => {
    // Khôi phục lại dữ liệu gốc từ originalProfile
    profile.value.fullName = originalProfile.value.fullName;
    profile.value.address = originalProfile.value.address;
    profile.value.phoneNumber = originalProfile.value.phoneNumber;
    isEditing.value = false;
};


// 2. Cập nhật Profile
const updateProfile = async () => {
    isSaving.value = true;
    try {
        const payload = {
            FullName: profile.value.fullName,
            Address: profile.value.address,
            PhoneNumber: profile.value.phoneNumber
        };

        await axios.put(API_PROFILE_URL, payload, {
            headers: { Authorization: `Bearer ${token.value}` }
        });

        // CẬP NHẬT LẠI STORE (Giữ nguyên logic của bạn)
        const currentUser = authGetters.user.value;
        const updatedUser = {
            ...currentUser,
            fullName: profile.value.fullName,
            address: profile.value.address,
            phoneNumber: profile.value.phoneNumber
        };
        authActions.setLogin(token.value, updatedUser);
        
        // 🔑 Cập nhật bản gốc sau khi lưu thành công
        originalProfile.value = { ...profile.value };

        isEditing.value = false;
        alert('Cập nhật thông tin thành công!');
    } catch (error) {
        console.error('Lỗi cập nhật Profile:', error);
        alert(error.response?.data || 'Cập nhật thất bại.');
    } finally {
        isSaving.value = false;
    }
};

onMounted(fetchProfile);
</script>

<template>
    <div class="profile-container py-5">
        <div class="card profile-card-custom shadow-lg border-0 mx-auto">
            
            <div class="card-header bg-white border-bottom d-flex justify-content-between align-items-center p-4">
                <h4 class="fw-bold mb-0 text-primary"> Hồ Sơ</h4>
                <button v-if="!isEditing" class="btn btn-sm btn-outline-primary fw-bold" @click="startEditing">
                    <i class="bi bi-pencil-square me-1"></i> Chỉnh sửa
                </button>
                <span v-else class="text-primary fw-bold">Đang chỉnh sửa...</span>
            </div>

            <div v-if="isLoading" class="text-center py-5">
                <div class="spinner-border text-primary" role="status"></div>
                <p class="mt-2">Đang tải thông tin...</p>
            </div>

            <form v-else @submit.prevent="updateProfile">
                <div class="card-body p-4">
                    <div class="row">
                        <div class="col-md-6 border-end pe-4">
                            <h5 class="fw-bold section-title-custom">THÔNG TIN CÁ NHÂN</h5>

                            <div class="mb-3">
                                <label class="form-label small fw-bold text-muted">Họ và tên</label>
                                <div class="input-group">
                                    <span class="input-group-text bg-white border-end-0"><i class="bi bi-person"></i></span>
                                    <input type="text" 
                                        class="form-control" 
                                        :class="{ 'bg-light': !isEditing }"
                                        v-model="profile.fullName" 
                                        :readonly="!isEditing" 
                                        required>
                                </div>
                            </div>

                            <div class="mb-3">
                                <label class="form-label small fw-bold text-muted">Email đăng nhập</label>
                                <div class="input-group">
                                    <span class="input-group-text bg-white border-end-0"><i class="bi bi-envelope"></i></span>
                                    <input type="email" class="form-control bg-light" 
                                            :value="profile.email" 
                                            readonly disabled>
                                </div>
                            </div>
                            
                            <div class="row g-3 mb-3">
                                <div class="col-md-6">
                                    <label class="form-label small fw-bold text-muted">Số điện thoại</label>
                                    <div class="input-group">
                                        <span class="input-group-text bg-white border-end-0"><i class="bi bi-phone"></i></span>
                                        <input type="tel" 
                                            class="form-control" 
                                            :class="{ 'bg-light': !isEditing }"
                                            v-model="profile.phoneNumber" 
                                            :readonly="!isEditing">
                                    </div>
                                </div>
                                <div class="col-md-6">
                                    <label class="form-label small fw-bold text-muted">Ngày tham gia</label>
                                    <div class="input-group">
                                        <span class="input-group-text bg-white border-end-0"><i class="bi bi-calendar"></i></span>
                                        <input type="text" class="form-control bg-light" 
                                            :value="profile.createdAt.substring(0, 10)" 
                                            readonly disabled>
                                    </div>
                                </div>
                            </div>
                            
                            <div class="mb-3">
                                <label class="form-label small fw-bold text-muted">Địa chỉ</label>
                                <textarea class="form-control" rows="2"
                                          :class="{ 'bg-light': !isEditing }"
                                          v-model="profile.address" 
                                          :readonly="!isEditing"></textarea>
                            </div>
                        </div>

                        <div class="col-md-6 ps-4">
                            <h5 class="fw-bold section-title-custom">CÀI ĐẶT TÀI KHOẢN</h5>
                            
                            <div class="text-center mb-4">
                                <div class="profile-avatar mb-3 mx-auto bg-primary">
                                    {{ userInitials }}
                                </div>
                                <p class="text-muted small">Ảnh đại diện mặc định</p>
                            </div>
                            
                            <div class="mb-3 d-flex justify-content-between align-items-center">
                                <label class="form-label mb-0 fw-bold text-muted">Phân quyền (Role)</label>
                                <span class="badge bg-secondary fw-normal p-2">
                                    {{ profile.role }}
                                </span>
                            </div>
                            <p class="text-muted small mb-4 text-end">Không thể sửa quyền chính mình</p>
                            
                            <div class="d-flex justify-content-between align-items-center">
                                <label class="form-label mb-0 fw-bold text-muted">Trạng thái</label>
                                <div class="form-check form-switch">
                                    <input class="form-check-input" type="checkbox" role="switch" id="activeStatus" checked disabled>
                                    <label class="form-check-label" for="activeStatus">Đang hoạt động</label>
                                </div>
                            </div>

                        </div>
                    </div>
                </div>

                <div class="card-footer bg-white border-top d-flex justify-content-end gap-3 p-4">
                    <button v-if="isEditing" type="button" class="btn btn-light px-4 text-secondary" 
                             @click="cancelEditing">Hủy bỏ</button>
                    <button v-if="isEditing" type="submit" class="btn btn-primary px-4 fw-bold" :disabled="isSaving">
                        <span v-if="isSaving" class="spinner-border spinner-border-sm me-1"></span>
                        Lưu người dùng
                    </button>
                </div>
            </form>
        </div>
    </div>
</template>

<style scoped>
/* Thay đổi màu (Primary/Secondary) và định hình bố cục giống ảnh */

.profile-card-custom {
    max-width: 800px;
    border-radius: 12px;
    overflow: hidden;
}

.section-title-custom {
    font-size: 0.9rem;
    color: #495057; /* Màu xám đậm */
    margin-bottom: 15px;
    padding-bottom: 5px;
    border-bottom: 1px dashed #ced4da;
}

/* INPUT STYLES */
.form-control {
    border-radius: 6px;
    border: 1px solid #ced4da;
    transition: background-color 0.2s, border-color 0.2s;
}
.form-control.bg-light {
    background-color: #f8f9fa !important;
    border-color: #e9ecef;
}
.form-control[readonly] {
    border-color: transparent; /* KHÔNG CÓ BORDER KHI READONLY */
    background-color: transparent !important;
    font-weight: 500;
}
.input-group-text {
    border-radius: 6px 0 0 6px !important;
    color: #495057;
    background-color: white !important;
    border-right: none;
    border-color: #ced4da;
}
.input-group:focus-within .input-group-text:not([disabled]) {
    border-color: #0d6efd;
}

/* AVATAR */
.profile-avatar {
    width: 80px;
    height: 80px;
    border-radius: 50%;
    display: flex;
    align-items: center;
    justify-content: center;
    font-size: 1.5rem;
    font-weight: bold;
    color: white;
    background-color: #0d6efd; /* Màu xanh Primary */
}

/* SWITCH */
.form-switch .form-check-input:checked {
    background-color: #198754; /* Màu xanh lá (Active) */
    border-color: #198754;
}

/* NÚT LƯU */
.card-footer .btn-primary {
    background-color: #0d6efd; /* Màu xanh Primary */
    border-color: #0d6efd;
    transition: background-color 0.2s;
}
</style>