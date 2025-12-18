<!-- src/views/AdminReviewView.vue -->
<script setup>
    import { ref, onMounted } from 'vue';
    import axios from 'axios';
    import { useRouter } from 'vue-router';
    import { authGetters, authActions } from '@/stores/auth';
    
    const router = useRouter();
    const reviews = ref([]);
    const isLoading = ref(true);
    const errorMessage = ref('');
    
    const API_REVIEWS_URL = '/api/Reviews';
    
    // 🔑 Lấy token đúng chuẩn (ref/computed)
    const token = authGetters.token;
    
    const getAuthHeaders = () => {
        const token = localStorage.getItem('authToken');
        return { Authorization: `Bearer ${token}` };
    };
    
    const formatDate = (dateString) => {
        if (!dateString) return 'N/A';
        return new Date(dateString).toLocaleDateString('vi-VN');
    };
    
    const formatTime = (dateString) => {
        if (!dateString) return '';
        return new Date(dateString).toLocaleTimeString('vi-VN');
    };
    
    // 🔥 LOAD tất cả Reviews (kể cả đã xóa mềm)
    const fetchAllReviews = async () => {
        isLoading.value = true;
        errorMessage.value = '';
    
        try {
            const response = await axios.get(API_REVIEWS_URL, {
                headers: getAuthHeaders()
            });
            reviews.value = response.data;
        } catch (error) {
            console.error('Lỗi tải Reviews:', error);
            errorMessage.value = 'Không thể tải danh sách Reviews. Kiểm tra API & quyền Admin.';
    
            if (error.response && (error.response.status === 401 || error.response.status === 403)) {
                authActions.setLogout();
                router.push('/login');
            }
        } finally {
            isLoading.value = false;
        }
    };
    
    // 🔥 XÓA MỀM review
    const softDeleteReview = async (id) => {
        if (!confirm('Bạn có chắc chắn muốn XÓA đánh giá này không?')) return;
    
        try {
            await axios.delete(`${API_REVIEWS_URL}/${id}`, {
                headers: getAuthHeaders()
            });
    
            alert('Xóa mềm thành công!');
            fetchAllReviews();
        } catch (error) {
            console.error('Lỗi xóa đánh giá:', error);
            alert('Xóa thất bại!');
        }
    };
    
    // 🔥 KHÔI PHỤC review (ĐÃ SỬA API)
    const restoreReview = async (id) => {
        if (!confirm('Khôi phục đánh giá này?')) return;
    
        try {
            await axios.put(`${API_REVIEWS_URL}/restore/${id}`, {}, {
                headers: getAuthHeaders()
            });
    
            alert('Khôi phục thành công!');
            fetchAllReviews();
        } catch (error) {
            console.error('Lỗi khôi phục:', error);
            alert('Khôi phục thất bại!');
        }
    };
    
    onMounted(fetchAllReviews);
    </script>
    
    <template>
    <div class="card shadow-sm p-4 review-management">
        <h3 class="fw-bold text-primary mb-3">
            <i class="bi bi-chat-left-text me-2"></i> Quản lý Đánh giá
        </h3>
    
        <!-- Loading -->
        <div v-if="isLoading" class="text-center p-5">
            <div class="spinner-border text-primary"></div>
            <p class="mt-2">Đang tải dữ liệu...</p>
        </div>
    
        <!-- Error -->
        <div v-else-if="errorMessage" class="alert alert-danger">
            {{ errorMessage }}
        </div>
    
        <!-- Empty -->
        <div v-else-if="reviews.length === 0" class="text-center text-muted p-5">
            Chưa có đánh giá nào.
        </div>
    
        <!-- Table -->
        <div v-else class="table-responsive">
            <table class="table table-striped table-hover align-middle">
    
                <thead>
                    <tr>
                        <th>ID</th>
                        <th>Sản phẩm</th>
                        <th>Người dùng</th>
                        <th>Rating</th>
                        <th>Bình luận</th>
                        <th>Ngày tạo</th>
                        <th>Trạng thái</th>
                        <th>Hành động</th>
                    </tr>
                </thead>
    
                <tbody>
                    <tr
                        v-for="review in reviews"
                        :key="review.id"
                        :class="{ 'table-warning': review.deletedAt }"
                    >
                        <td>{{ review.id }}</td>
                        <td>{{ review.productId }}</td>
                        <td>{{ review.userName || 'Ẩn danh' }}</td>
    
                        <td>
                            <span class="text-warning fw-bold">{{ '★'.repeat(review.rating) }}</span>
                            ({{ review.rating }}/5)
                        </td>
    
                        <td>{{ review.comment.substring(0, 50) }}...</td>
    
                        <td>
                            {{ formatDate(review.createdAt) }}
                            -
                            {{ formatTime(review.createdAt) }}
                        </td>
    
                        <td>
                            <span v-if="review.deletedAt" class="badge bg-danger">Đã xóa</span>
                            <span v-else class="badge bg-success">Hoạt động</span>
                        </td>
    
                        <td>
                            <!-- <router-link
                                :to="`/admin/reviews/edit/${review.id}`"
                                class="btn btn-sm btn-info text-white me-2"
                                :disabled="review.deletedAt"
                            >
                                Sửa
                            </router-link> -->
    
                            <button
                                v-if="!review.deletedAt"
                                class="btn btn-sm btn-danger"
                                @click="softDeleteReview(review.id)"
                            >
                                Xóa
                            </button>
    
                            <button
                                v-else
                                class="btn btn-sm btn-success"
                                @click="restoreReview(review.id)"
                            >
                                Khôi phục
                            </button>
                        </td>
    
                    </tr>
                </tbody>
    
            </table>
        </div>
    </div>
    </template>
    
    <style scoped>
    .review-management {
        background: #fff;
        border-radius: 8px;
    }
    .table-warning {
        opacity: 0.7;
    }
    </style>
    