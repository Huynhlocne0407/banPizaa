<script setup>
    import { ref, onMounted } from 'vue';
    import axios from 'axios';
    import { useRoute, useRouter } from 'vue-router';
    import { authActions } from '@/stores/auth'; 
        
    const route = useRoute();
    const router = useRouter();
    const productId = ref(route.params.id);
    const fileInput = ref(null); 
        
    const productData = ref({
        Id: productId.value,
        Name: '',
        Price: 0,
        Description: '',
        CategoryId: null,
        IsAvailable: true,
        ImageUrl: '', 
        FImageFile: null 
    });
    // ... (categories, API_URLs, isLoading, isSaving, getAuthHeaders, fetchCategories, fetchProductDetails, handleFileChange) ...
    
    const categories = ref([]);
    const API_FOODS_URL = '/api/Foods';
    const API_CATEGORY_URL = '/api/Category'; 
    const isLoading = ref(true);
    const isSaving = ref(false);
    
    const getAuthHeaders = () => {
        const token = localStorage.getItem('authToken');
        return { Authorization: `Bearer ${token}` };
    };
    
    const fetchCategories = async () => { 
        try {
            const response = await axios.get(API_CATEGORY_URL);
            categories.value = response.data;
        } catch (error) {
            console.error('Lỗi tải danh mục:', error);
        }
    };
    
    const fetchProductDetails = async () => { 
        isLoading.value = true;
        try {
            const response = await axios.get(`${API_FOODS_URL}/${productId.value}`, {
                headers: getAuthHeaders()
            });
            const data = response.data;
            
            productData.value.Name = data.name;
            productData.value.Price = data.price;
            productData.value.Description = data.description;
            productData.value.CategoryId = data.categoryId;
            productData.value.IsAvailable = data.isAvailable;
            productData.value.ImageUrl = data.imageUrl; 
        
        } catch (error) {
            console.error('Lỗi tải chi tiết sản phẩm:', error);
            alert('Không tìm thấy sản phẩm này hoặc bạn không có quyền.');
            router.push({ name: 'admin-products' });
        } finally {
            isLoading.value = false;
        }
    };
    
    const handleFileChange = (event) => {
        const file = event.target.files ? event.target.files[0] : null;
        productData.value.FImageFile = file; 
    };
    
    
    // 3. Xử lý CẬP NHẬT sản phẩm (Gửi FormData)
    const handleUpdateProduct = async () => {
        if (!productData.value.Name || productData.value.Price <= 0 || !productData.value.CategoryId) {
            alert('Vui lòng nhập đủ các trường bắt buộc.');
            return;
        }
    
        isSaving.value = true;
        
        const newFile = productData.value.FImageFile; 
        const formData = new FormData();
    
        // 🔑 SỬA: Chuyển đổi các giá trị số và boolean sang string
        formData.append('IsAvailable', productData.value.IsAvailable ? 'True' : 'False'); 
        formData.append('Name', productData.value.Name);
        formData.append('Price', productData.value.Price.toString()); // <-- FIX: Chuyển Price sang string
        formData.append('Description', productData.value.Description || '');
        formData.append('CategoryId', productData.value.CategoryId.toString()); // <-- FIX: Chuyển CategoryId sang string
        
        if (newFile) {
            formData.append('FImageFile', newFile);
        } 
        
        // Gửi ImageUrl cũ
        formData.append('ImageUrl', productData.value.ImageUrl || '');
        
        try {
            await axios.put(`${API_FOODS_URL}/${productId.value}`, formData, {
                headers: {
                    ...getAuthHeaders(),
                    'Content-Type': 'multipart/form-data' 
                }
            });
            
            alert('Cập nhật sản phẩm thành công!');
            router.push({ name: 'admin-products' }); 
            
        } catch (error) {
            console.error('LỖI SERVER/NETWORK:', error.response); 
            alert('Cập nhật sản phẩm thất bại. Kiểm tra console để biết chi tiết lỗi.');
        } finally {
            isSaving.value = false;
        }
    };
    
    onMounted(() => {
        fetchCategories();
        fetchProductDetails();
    });
    </script>
    
    <template>
        <div class="card shadow-lg p-5 product-edit-form">
            
            <h3 class="fw-bold text-info mb-4">
                <i class="bi bi-pencil-square me-2"></i> Chỉnh sửa Sản phẩm: #{{ productId }}
            </h3>
        
            <div v-if="isLoading" class="text-center p-5">
                <div class="spinner-border text-info" role="status"></div>
                <p class="mt-2">Đang tải chi tiết sản phẩm...</p>
            </div>
            
            <form v-else @submit.prevent="handleUpdateProduct">
                
                <div class="mb-3">
                    <label for="name" class="form-label">Tên sản phẩm (*)</label>
                    <input type="text" id="name" class="form-control" v-model="productData.Name" required>
                </div>
        
                <div class="row">
                    <div class="col-md-6 mb-3">
                        <label for="price" class="form-label">Giá (VNĐ) (*)</label>
                        <input type="number" id="price" class="form-control" v-model.number="productData.Price" required min="1000">
                    </div>
        
                    <div class="col-md-6 mb-3">
                        <label for="category" class="form-label">Danh mục (*)</label>
                        <select id="category" class="form-select" v-model.number="productData.CategoryId" required>
                            <option v-for="cat in categories" :key="cat.id" :value="cat.id">
                                {{ cat.name }}
                            </option>
                        </select>
                    </div>
                </div>
        
                <div class="mb-3">
                    <label for="description" class="form-label">Mô tả</label>
                    <textarea id="description" class="form-control" v-model="productData.Description" rows="3"></textarea>
                </div>
                
                <div class="form-check mb-4">
                    <input class="form-check-input" type="checkbox" id="isAvailable" v-model="productData.IsAvailable">
                    <label class="form-check-label" for="isAvailable">
                        Có sẵn (Is Available)
                    </label>
                </div>
                
                <div v-if="productData.ImageUrl" class="mb-3">
                    <label class="form-label">Ảnh hiện tại (Server):</label>
                    <img :src="'/uploads/' + productData.ImageUrl" alt="Current Product Image" style="max-height: 100px; border: 1px solid #ccc; display: block;">
                </div>
        
                <div class="mb-4">
                    <label for="newImage" class="form-label">Thay đổi Ảnh (Upload từ máy tính)</label>
                    <input 
                        type="file" 
                        id="newImage" 
                        class="form-control" 
                        ref="fileInput" 
                        @change="handleFileChange" 
                        accept="image/*"
                    >
                    <small class="text-muted">Chọn file mới sẽ thay thế ảnh hiện tại.</small>
                </div>
        
                <div class="d-flex justify-content-between">
                    <button type="button" class="btn btn-outline-secondary" @click="router.push({ name: 'admin-products' })">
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
    .product-edit-form {
        background-color: #fff;
        border-radius: 8px;
    }
    </style>