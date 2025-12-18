<script setup>
    import { ref, onMounted } from 'vue';
    import axios from 'axios';
    import { useRouter } from 'vue-router';
    import { authActions } from '@/stores/auth'; 
        
    const router = useRouter();
        
    const productData = ref({
        Name: '',
        Price: 0,
        Description: '',
        CategoryId: null,
        IsAvailable: true,
        FImageFile: null // File object mới được chọn
    });
    
    const categories = ref([]);
    const fileInput = ref(null); 
    const API_FOODS_URL = '/api/Foods';
    const API_CATEGORY_URL = '/api/Category'; 

    const isLoading = ref(false);
    const isSaving = ref(false);
    
    const getAuthHeaders = () => {
        const token = localStorage.getItem('authToken');
        return { Authorization: `Bearer ${token}` };
    };
    
    const fetchCategories = async () => { 
        try {
            isLoading.value = true;
            const response = await axios.get(API_CATEGORY_URL); 
            categories.value = response.data;
            if (categories.value.length > 0) {
                productData.value.CategoryId = categories.value[0].id; 
            }
        } catch (error) {
            console.error('Lỗi tải danh mục:', error);
        } finally {
            isLoading.value = false;
        }
    };
    
    const handleFileChange = (event) => {
        const file = event.target.files ? event.target.files[0] : null;
        productData.value.FImageFile = file;
    };
    
    const handleCreateProduct = async () => {
        if (!productData.value.Name || productData.value.Price <= 0 || !productData.value.CategoryId) {
            alert('Vui lòng nhập đủ các trường bắt buộc.');
            return;
        }
    
        isSaving.value = true;
    
        const formData = new FormData();
        
        // Gửi các trường text
        formData.append('Name', productData.value.Name);
        formData.append('Price', productData.value.Price);
        formData.append('Description', productData.value.Description || '');
        formData.append('CategoryId', productData.value.CategoryId);
        // FIX: Chuyển đổi Boolean sang string 'True'/'False'
        formData.append('IsAvailable', productData.value.IsAvailable ? 'True' : 'False');
        
        // Xử lý file
        if (productData.value.FImageFile) {
            formData.append('FImageFile', productData.value.FImageFile);
        }
        
        try {
            await axios.post(API_FOODS_URL, formData, {
                headers: {
                    ...getAuthHeaders(),
                    // Không set Content-Type
                }
            });
            
            alert('Tạo sản phẩm mới thành công!');
            router.push({ name: 'admin-products' }); 
            
        } catch (error) {
            console.error('LỖI TẠO SẢN PHẨM:', error.response); 
            let errorMsg = 'Tạo sản phẩm thất bại. ';
            if (error.response && error.response.data && error.response.data.errors) {
                errorMsg += Object.values(error.response.data.errors).flat().join(', ');
            } else if (error.response && typeof error.response.data === 'string') {
                errorMsg += error.response.data;
            } else {
                 errorMsg += 'Kiểm tra log console.';
            }
            alert(errorMsg);
        } finally {
            isSaving.value = false;
        }
    };
    
    onMounted(fetchCategories);
    </script>
    
    <template>
        <div class="card shadow-lg p-5 product-create-form">
            <h3 class="fw-bold text-success mb-4"><i class="bi bi-plus-circle-fill me-2"></i> Thêm Sản phẩm mới</h3>
            
            <div v-if="isLoading" class="text-center p-5">
                <div class="spinner-border text-info" role="status"></div>
                <p class="mt-2">Đang tải danh mục...</p>
            </div>
    
            <form v-else @submit.prevent="handleCreateProduct">
                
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
                            <option :value="null" disabled>-- Chọn danh mục --</option>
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
    
                <div class="mb-3">
                    <label for="image" class="form-label">Ảnh sản phẩm</label>
                    <input type="file" id="image" class="form-control" ref="fileInput" @change="handleFileChange" accept="image/*">
                    <small class="text-muted">Chỉ chấp nhận file jpg, png, gif, webp.</small>
                </div>
                
                <div class="form-check mb-4">
                    <input class="form-check-input" type="checkbox" id="isAvailable" v-model="productData.IsAvailable">
                    <label class="form-check-label" for="isAvailable">
                        Có sẵn (Is Available)
                    </label>
                </div>
    
                <div class="d-flex justify-content-between">
                    <button type="button" class="btn btn-outline-secondary" @click="router.push({ name: 'admin-products' })">
                        <i class="bi bi-x-lg me-1"></i> Hủy
                    </button>
                    <button type="submit" class="btn btn-success" :disabled="isSaving">
                        <span v-if="isSaving" class="spinner-border spinner-border-sm me-2"></span>
                        <i v-else class="bi bi-save me-1"></i> Lưu Sản phẩm
                    </button>
                </div>
            </form>
        </div>
    </template>
    
    <style scoped>
    .product-create-form {
        background-color: #fff;
        border-radius: 8px;
    }
    </style>