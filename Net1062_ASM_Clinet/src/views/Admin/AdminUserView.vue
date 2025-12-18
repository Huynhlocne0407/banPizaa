<script setup>
import { ref, onMounted, computed } from 'vue';
import axios from 'axios';
import { authActions } from '@/stores/auth';
import { useRouter } from 'vue-router';

const router = useRouter();
const users = ref([]);
const API_BASE_URL = '/api/User';

const isLoading = ref(true);
const errorMessage = ref('');
const searchTerm = ref(''); 

const getAuthHeaders = () => {
    const token = localStorage.getItem('authToken'); 
    return { Authorization: `Bearer ${token}` };
};

// 🔑 Hàm cắt chuỗi
const truncateText = (text, maxLength) => {
    if (!text) return 'N/A';
    if (text.length > maxLength) {
        return text.substring(0, maxLength) + '...';
    }
    return text;
};

// 🔑 THÊM LOGIC LỌC NGƯỜI DÙNG
const filteredUsers = computed(() => {
    if (!searchTerm.value) {
        return users.value;
    }
    const search = searchTerm.value.toLowerCase();
    return users.value.filter(user => 
        (user.fullName && user.fullName.toLowerCase().includes(search)) ||
        (user.email && user.email.toLowerCase().includes(search))
    );
});

// 🔑 LOGIC HIỂN THỊ TRẠNG THÁI VÀ ROLE
const getUserStatusText = (status) => {
    switch (status) {
        case 1: return { text: 'Hoạt động', color: 'text-success', badge: 'badge bg-success' };
        case 2: return { text: 'Không hoạt động', color: 'text-warning', badge: 'badge bg-warning' };
        case 3: return { text: 'Đã khóa', color: 'text-danger', badge: 'badge bg-danger' };
        default: return { text: 'Chưa rõ', color: 'text-muted', badge: 'badge bg-secondary' };
    }
};

const getUserRoleBadge = (role) => {
    const roleMap = {
        'Admin': 'badge bg-danger',
        'Editor': 'badge bg-warning text-dark',
        'User': 'badge bg-primary'
    };
    return roleMap[role] || 'badge bg-secondary';
};

const fetchUsers = async () => {
    isLoading.value = true;
    errorMessage.value = '';
    try {
        const response = await axios.get(API_BASE_URL, {
            headers: getAuthHeaders()
        });
        
        users.value = response.data.map(user => ({
            ...user,
            role: user.roleName || user.role || 'User', 
            createAt: user.createAt || user.createdAt 
        }));
        
    } catch (error) {
        console.error('Lỗi tải người dùng:', error);
        errorMessage.value = 'Không thể tải danh sách người dùng. Vui lòng kiểm tra quyền truy cập.';
        if (error.response && (error.response.status === 401 || error.response.status === 403)) {
             authActions.setLogout();
             router.push('/login');
        }
    } finally {
        isLoading.value = false;
    }
};

const softDeleteUser = async (id) => {
    if (!confirm('Bạn có chắc chắn muốn XÓA TẠM THỜI (Soft Delete) người dùng này không?')) return;
    
    try {
        await axios.delete(`${API_BASE_URL}/${id}`, {
            headers: getAuthHeaders()
        });
        alert(`Người dùng ${id} đã được xóa mềm thành công!`);
        fetchUsers(); 
    } catch (error) {
        console.error('Lỗi xóa người dùng:', error.response);
        let errorMsg = error.response?.data || 'Xóa người dùng thất bại.';
        alert(errorMsg);
    }
};

const restoreUser = async (id) => {
    if (!confirm('Bạn có chắc chắn muốn KHÔI PHỤC người dùng này không?')) return;
    
    try {
        await axios.post(`${API_BASE_URL}/${id}/restore`, {}, {
            headers: getAuthHeaders()
        });
        alert('Khôi phục người dùng thành công!');
        fetchUsers(); 
    } catch (error) {
        console.error('Lỗi khôi phục người dùng:', error.response);
        let errorMsg = error.response?.data || 'Khôi phục người dùng thất bại.';
        alert(errorMsg);
    }
};
    
onMounted(fetchUsers);
</script>

<template>
    <div class="card shadow-lg p-4 user-management">
        <div class="d-flex justify-content-between align-items-center mb-4 border-bottom pb-3">
            <h3 class="fw-bold text-dark m-0"><i class="bi bi-people-fill me-2 text-primary"></i> Quản lí Người dùng</h3>

                <div class="d-flex align-items-center flex-nowrap">
                    <div class="input-group me-3 search-input-custom flex-grow-1">
                        <input
                            type="text"
                            class="form-control"
                            placeholder="Tìm tên, email..."
                            v-model="searchTerm" >
                        <span class="input-group-text bg-white border-start-0">
                            <i class="bi bi-search text-muted"></i>
                        </span>
                    </div>

                    <button
                        class="btn btn-primary fw-bold btn-rect-custom text-nowrap"
                        @click="router.push('/admin/users/create')">
                        <i class="bi bi-plus-lg me-1"></i> Thêm User
                    </button>
                </div>
        </div>
        
        <div v-if="isLoading" class="text-center p-5">
            <div class="spinner-border text-primary" role="status"></div>
            <p class="mt-2">Đang tải danh sách người dùng...</p>
        </div>
        
        <div v-else-if="errorMessage" class="alert alert-danger">{{ errorMessage }}</div>

        <div v-else-if="filteredUsers.length === 0" class="text-center p-5 text-muted">
            Không tìm thấy người dùng nào phù hợp.
        </div>
        
        <div v-else class="table-responsive">
            <table class="table table-striped table-hover align-middle table-custom">
                <thead class="table-light">
                    <tr>
                        <th style="width: 20%;">NGƯỜI DÙNG</th> 
                        <th style="width: 20%;">LIÊN HỆ</th>
                        <th style="width: 15%;">ĐỊA CHỈ</th>
                        <th style="width: 10%;">VAI TRÒ</th>
                        <th style="width: 10%;">NGÀY THAM GIA</th>
                        <th style="width: 10%;">TRẠNG THÁI</th>
                        <th style="width: 15%;">HÀNH ĐỘNG</th>
                    </tr>
                </thead>
                <tbody>
                    <tr v-for="user in filteredUsers" :key="user.id">
                        <td>
                            <div class="d-flex align-items-center">
                                <div class="user-avatar-custom me-3">
                                    {{ user.fullName ? user.fullName.substring(0, 2).toUpperCase() : 'NA' }}
                                </div>
                                <div>
                                    <span class="fw-bold text-dark">{{ truncateText(user.fullName, 20) }}</span>
                                    <span class="d-block text-muted small">ID: #{{ truncateText(user.id, 4) }}</span>
                                </div>
                            </div>
                        </td>
                        <td>
                            <span class="d-block small text-muted"><i class="bi bi-envelope me-1"></i> {{ truncateText(user.email, 20) }}</span>
                            <span class="d-block small text-muted"><i class="bi bi-phone me-1"></i> {{ user.phoneNumber || 'N/A' }}</span>
                        </td>
                        <td>{{ truncateText(user.address, 15) || 'N/A' }}</td>
                        <td>
                            <span :class="getUserRoleBadge(user.role)">{{ user.role.toUpperCase() }}</span>
                        </td>
                        <td>{{ new Date(user.createAt).toLocaleDateString('vi-VN') }}</td>
                        <td>
                            <span :class="getUserStatusText(user.status).color" class="fw-bold">
                                • {{ getUserStatusText(user.status).text }}
                            </span>
                        </td>
                        <td>
                            <button class="btn btn-sm btn-outline-info border-0 me-1" @click="router.push(`/admin/users/edit/${user.id}`)">
                                <i class="bi bi-pencil"></i>
                            </button>
                            <button v-if="user.status === 1" class="btn btn-sm btn-outline-danger border-0" @click="softDeleteUser(user.id)">
                                <i class="bi bi-trash"></i>
                            </button>
                            <button v-else class="btn btn-sm btn-outline-success border-0" @click="restoreUser(user.id)">
                                <i class="bi bi-arrow-counterclockwise"></i>
                            </button>
                        </td>
                    </tr>
                </tbody>
            </table>
        </div>
    </div>
</template>

<style scoped>
.user-management {
    background-color: #fff;
    border-radius: 8px;
}

/* 🔑 NÚT THÊM USER HÌNH CHỮ NHẬT */
.btn-rect-custom {
    border-radius: 4px; 
    font-size: 0.95rem;
    padding: 8px 15px; 
}

/* 🔑 TÌM KIẾM - ĐÃ SỬA KÍCH THƯỚC */
.search-input-custom {
    max-width: 250px; /* Giảm từ 300px xuống 250px */
}
.search-input-custom .form-control {
    border-right: none;
}
.search-input-custom .input-group-text {
    border-left: none;
}

/* 🔑 AVATAR CUSTOM (Màu trung tính) */
.user-avatar-custom {
    width: 40px;
    height: 40px;
    border-radius: 50%;
    display: flex;
    align-items: center;
    justify-content: center;
    font-size: 0.75rem;
    font-weight: bold;
    color: white;
    background-color: #ced4da; /* Màu xám nhạt */
}

/* 🔑 TABLE CUSTOM (Màu trắng chủ đạo) */
.table-custom {
    --bs-table-hover-bg: #f5f5f5;
}
.table-custom thead th {
    font-size: 0.9rem;
    color: #6c757d;
    font-weight: 600;
}
.table-custom tbody td {
    padding: 12px 8px;
}

/* 🔑 BADGES (Thẻ vai trò) */
.badge {
    padding: 6px 10px;
    font-size: 0.75rem;
    font-weight: 700;
    border-radius: 4px;
}

/* 🔑 NÚT HÀNH ĐỘNG */
.btn-outline-info, .btn-outline-danger, .btn-outline-success {
    font-size: 1rem;
}
</style>