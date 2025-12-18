<script setup>
    import { ref, onMounted } from 'vue';
    import axios from 'axios';
    import { authActions } from '@/stores/auth';
    import { useRouter } from 'vue-router';
    
    const router = useRouter();
    const products = ref([]);
    const API_BASE_URL = '/api/Foods';
    
    const isLoading = ref(true);
    const errorMessage = ref('');
    
    const getAuthHeaders = () => {
        const token = localStorage.getItem('authToken');
        return { Authorization: `Bearer ${token}` };
    };
    
    const formatPrice = (price) => {
        if (price === undefined || price === null) return 'N/A';
        return Number(price).toLocaleString('vi-VN') + ' ₫';
    };
    
    const fetchProducts = async () => {
        isLoading.value = true;
        errorMessage.value = '';
        try {
            const response = await axios.get(`${API_BASE_URL}/admin`, {
                headers: getAuthHeaders()
            });
            products.value = response.data;
        } catch (error) {
            console.error('Lỗi tải sản phẩm:', error);
            errorMessage.value = 'Không thể tải danh sách sản phẩm. Vui lòng kiểm tra quyền truy cập.';
    
            if (error.response && (error.response.status === 401 || error.response.status === 403)) {
                authActions.setLogout();
                router.push('/login');
            }
        } finally {
            isLoading.value = false;
        }
    };
    
    // Xóa mềm món ăn
    const softDeleteProduct = async (id) => {
        if (!confirm('Bạn có chắc chắn muốn XÓA TẠM THỜI sản phẩm này không?')) return;
    
        try {
            await axios.delete(`${API_BASE_URL}/${id}`, {
                headers: getAuthHeaders()
            });
            alert('Xóa mềm sản phẩm thành công!');
            fetchProducts();
        } catch (error) {
            console.error('Lỗi xóa sản phẩm:', error);
            alert('Xóa sản phẩm thất bại.');
        }
    };
    
    // Khôi phục món ăn
    const restoreProduct = async (id) => {
        if (!confirm('Bạn có chắc chắn muốn KHÔI PHỤC sản phẩm này không?')) return;
    
        try {
            await axios.put(`${API_BASE_URL}/restore/${id}`, {}, {
                headers: getAuthHeaders()
            });
            alert('Khôi phục sản phẩm thành công!');
            fetchProducts();
        } catch (error) {
            console.error('Lỗi khôi phục sản phẩm:', error);
            alert('Khôi phục sản phẩm thất bại.');
        }
    };
    
    onMounted(fetchProducts);
    </script>
    
    <template>
        <div class="card shadow-sm p-4 product-management">
            <h3 class="fw-bold text-danger mb-3">
                <i class="bi bi-box-seam me-2"></i> Quản lí Sản phẩm
            </h3>
    
            <div class="d-flex justify-content-end mb-3">
                <button class="btn btn-success" @click="router.push('/admin/products/create')">
                    <i class="bi bi-plus-lg me-1"></i> Thêm Sản phẩm mới
                </button>
            </div>
    
            <!-- Loading -->
            <div v-if="isLoading" class="text-center p-5">
                <div class="spinner-border text-danger" role="status"></div>
                <p class="mt-2">Đang tải dữ liệu sản phẩm...</p>
            </div>
    
            <!-- Error -->
            <div v-else-if="errorMessage" class="alert alert-danger">
                {{ errorMessage }}
            </div>
    
            <!-- No products -->
            <div v-else-if="products.length === 0" class="text-center p-5 text-muted">
                Chưa có sản phẩm nào được tạo.
            </div>
    
            <!-- Table -->
            <div v-else class="table-responsive">
                <table class="table table-striped table-hover align-middle">
                    <thead>
                        <tr>
                            <th>Ảnh</th>
                            <th>ID</th>
                            <th>Tên món ăn</th>
                            <th>Danh mục</th>
                            <th>Giá</th>
                            <th>Trạng thái</th>
                            <th>Ngày tạo</th>
                            <th>Hành động</th>
                        </tr>
                    </thead>
    
                    <tbody>
                        <tr v-for="product in products" :key="product.id" :class="{ 'table-warning': product.deletedAt }">
                            <td>
                                <img v-if="product.imageUrl" :src="product.imageUrl"
                                    style="width: 50px; height: 50px; object-fit: cover; border-radius: 4px;"
                                    :alt="product.name">
                                <span v-else>N/A</span>
                            </td>
    
                            <td>{{ product.id }}</td>
    
                            <td>
                                {{ product.name }}
                                <span v-if="product.deletedAt" class="badge bg-danger ms-2">Đã Xóa</span>
                            </td>
    
                            <td>{{ product.categoryName || 'N/A' }}</td>
    
                            <td>{{ formatPrice(product.price) }}</td>
    
                            <td>
                                <span :class="{ 'text-success': product.isAvailable, 'text-danger': !product.isAvailable }">
                                    {{ product.isAvailable ? 'Có sẵn' : 'Hết hàng' }}
                                </span>
                            </td>
    
                            <td>{{ new Date(product.createdAt).toLocaleDateString('vi-VN') }}</td>
    
                            <td>
                                <button class="btn btn-sm btn-info me-2"
                                    @click="router.push(`/admin/products/edit/${product.id}`)"
                                    :disabled="product.deletedAt">
                                    Sửa
                                </button>
    
                                <button v-if="!product.deletedAt" class="btn btn-sm btn-danger"
                                    @click="softDeleteProduct(product.id)">
                                    Xóa
                                </button>
    
                                <button v-else class="btn btn-sm btn-success" @click="restoreProduct(product.id)">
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
    .product-management {
        background-color: #fff;
        border-radius: 8px;
    }
    .table-warning {
        opacity: 0.7;
    }
    </style>
    