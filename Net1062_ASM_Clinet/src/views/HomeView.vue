<script setup>
import { useRouter } from 'vue-router';
import { authGetters, authActions, authState } from '@/stores/auth';
import { computed, ref, onMounted } from 'vue';
import { useCartStore } from '@/stores/cart';
import axios from 'axios';

// --- Logic Authentication & Navigation ---
const router = useRouter();
const isAuthenticated = authGetters.isAuthenticated;
const userName = authGetters.userName;
const userRole = authGetters.userRole;
const cartStore = useCartStore();

const isAdministrator = computed(() => {
    return isAuthenticated.value && userRole.value === 'Admin';
});

const handleLogout = () => {
    authActions.setLogout();
    alert('Đăng xuất thành công!');
    router.push('/login');
};

// --- Logic Sản phẩm & Scrollspy ---
const productsGrouped = ref([]);
const combos = ref([]);
const activeVouchers = ref([]); 
const loading = ref(true);
const apiError = ref(null);
const activeCategory = ref(null);
const API_BASE_URL = 'https://localhost:7119';
const API_COMBOS_URL = '/api/Comboes';
const API_VOUCHERS_URL = '/api/Vouchers'; 
const COMBO_VIRTUAL_ID = 0; 

// 🔑 LOGIC TÌM KIẾM
const searchQuery = ref('');      
const allProductsMaster = ref([]); 

// 🔑 REF MỚI CHO CONTAINER VOUCHER để cuộn
const voucherContainerRef = ref(null);

// 🖼️ Hàm xử lý link ảnh từ API (.NET)
const formatImage = (imgPath) => {
    if (!imgPath) return "/Img/default.png";
    return imgPath.startsWith('/') ? `${API_BASE_URL}${imgPath}` : `${API_BASE_URL}/${imgPath}`;
};

// 🔑 Hàm định dạng giá tiền
const formatPrice = (price) => {
    if (price === undefined || price === null) return 'N/A';
    return Number(price).toLocaleString('vi-VN') + ' ₫';
};

// 🔑 HÀM CUỘN VOUCHER CAROUSEL BẰNG NÚT
const scrollVouchers = (direction) => {
    const container = voucherContainerRef.value;
    if (container) {
        // Cuộn 350px để nhảy qua 1 thẻ voucher
        const scrollAmount = 350; 
        const newScrollLeft = container.scrollLeft + (direction === 'left' ? -scrollAmount : scrollAmount);
        
        container.scrollTo({
            left: newScrollLeft,
            behavior: 'smooth'
        });
    }
};

// 🔑 XỬ LÝ LỌC VÀ HIỂN THỊ DỰA TRÊN TÌM KIẾM
const filteredItems = computed(() => {
    if (!searchQuery.value) {
        return allProductsMaster.value; 
    }
    const query = searchQuery.value.toLowerCase();
    
    return allProductsMaster.value.filter(item => 
        item.searchableName.includes(query)
    );
});

const filteredCombos = computed(() => {
    return filteredItems.value.filter(item => item.isCombo);
});

const filteredProductsGrouped = computed(() => {
    const filteredFoodsMap = new Map();
    
    filteredItems.value
        .filter(item => !item.isCombo)
        .forEach(item => filteredFoodsMap.set(item.id, item));

    return productsGrouped.value.map(group => ({
        ...group,
        products: group.products.filter(p => filteredFoodsMap.has(p.id))
    })).filter(group => group.products.length > 0);
});


// 🔑 Scrollspy & cuộn mượt
const selectCategory = (categoryId) => {
    activeCategory.value = categoryId;
    if (categoryId === null) {
        window.scrollTo({ top: 0, behavior: 'smooth' });
        return;
    }
    const idString = categoryId === COMBO_VIRTUAL_ID ? 'combo-section' : `category-${categoryId}`;
    const targetElement = document.getElementById(idString);
    if (targetElement) {
        window.scrollTo({ top: targetElement.offsetTop - 120, behavior: 'smooth' });
    }
};

const handleIntersection = (entries) => {
    entries.forEach(entry => {
        const categoryId = entry.target.dataset.categoryId ? parseInt(entry.target.dataset.categoryId) : COMBO_VIRTUAL_ID;
        if (entry.isIntersecting) activeCategory.value = categoryId;
    });
};

const observeCategories = () => {
    const observer = new IntersectionObserver(handleIntersection, { rootMargin: '-100px 0px -75% 0px', threshold: 0 });
    document.querySelectorAll('.category-section-title, .combo-section-title').forEach(el => observer.observe(el));
};

// 🔑 Lấy sản phẩm & combo & voucher từ API
const fetchProductsAndCombos = async () => {
    loading.value = true;
    apiError.value = null;
    try {
        const [categoryRes, foodRes, comboRes, voucherRes] = await Promise.all([
            axios.get('/api/Category'),
            axios.get('/api/Foods/user'),
            axios.get(`${API_COMBOS_URL}/active`),
            axios.get(API_VOUCHERS_URL) 
        ]);
        const categories = categoryRes.data;
        const foods = foodRes.data;
        
        // Tạo master list có thuộc tính tìm kiếm
        const fetchedCombos = comboRes.data.map(c => ({
            ...c,
            imageUrl: formatImage(c.imageUrl),
            isCombo: true,
            searchableName: c.name.toLowerCase(),
            categoryId: COMBO_VIRTUAL_ID
        }));
        
        const fetchedProductsGrouped = categories.map(cat => ({
            categoryId: cat.id,
            categoryName: cat.name,
            products: foods.filter(f => f.categoryId === cat.id).map(f => ({
                ...f,
                imageUrl: formatImage(f.imageUrl),
                isCombo: false,
                searchableName: f.name.toLowerCase(),
                categoryId: cat.id
            }))
        })).filter(group => group.products.length > 0);

        combos.value = fetchedCombos;
        productsGrouped.value = fetchedProductsGrouped;

        // Xây dựng master list để tìm kiếm
        allProductsMaster.value = [
            ...fetchedCombos,
            ...fetchedProductsGrouped.flatMap(group => group.products)
        ];
        
        const now = new Date();
        activeVouchers.value = voucherRes.data.filter(v => 
             v.isActive && new Date(v.expiredAt) > now
        ); 

    } catch (err) {
        console.error(err);
        apiError.value = 'Không thể tải dữ liệu sản phẩm, combo và khuyến mãi.';
    } finally {
        loading.value = false;
    }
};

// 🔑 USER
const userId = computed(() => authGetters.user.value?.id);
const token = computed(() => authGetters.user.value?.token);

// 🔑 THÊM SẢN PHẨM VÀO GIỎ HÀNG (Store + Backend)
const addToCartHandler = async (productId) => {
    if (!userId.value) {
        alert("Vui lòng đăng nhập để thêm sản phẩm!");
        router.push('/login');
        return;
    }
    try {
        await cartStore.addToCart(userId.value, productId, 1, token.value);
        alert("Đã thêm vào giỏ hàng!");
    } catch (err) {
        console.error(err);
        alert("Lỗi thêm giỏ hàng, thử lại");
    }
};

// 🔑 Logic xử lý nút "Nhận" Voucher (Frontend UX)
const handleReceiveVoucher = (voucherId, voucherCode) => {
    if (!userId.value) {
        alert("Vui lòng đăng nhập để nhận Voucher!");
        router.push('/login');
        return;
    }
    alert(`Bạn đã nhận thành công mã Voucher: ${voucherCode}!`);
};

// 🔑 Số lượng giỏ hàng trên header
const cartCount = computed(() => cartStore.cartData?.cartDetails?.reduce((s, i) => s + i.quantity, 0) || 0);

// 🔑 Mounted
onMounted(() => {
    fetchProductsAndCombos().then(() => {
        if (productsGrouped.value.length > 0 || combos.value.length > 0) {
            activeCategory.value = combos.value.length > 0 ? COMBO_VIRTUAL_ID : productsGrouped.value[0]?.categoryId;
            setTimeout(observeCategories, 500);
        }
    });

    if (userId.value) cartStore.loadCart(userId.value);
});
</script>


<template>
<div class="home">
    <div class="mt-4 container carousel-container-center">
        <div id="carouselExample" class="carousel slide shadow-sm rounded" data-bs-ride="carousel" data-bs-interval="5000">
            <div class="carousel-inner">
                <div class="carousel-item active">
                    <img src="/Img/banner1.jpg" class="d-block w-100 rounded" alt="banner 1" />
                </div>
                <div class="carousel-item">
                    <img src="/Img/banner2.jpg" class="d-block w-100 rounded" alt="banner 2" />
                </div>
                <div class="carousel-item">
                    <img src="/Img/banner3.jpg" class="d-block w-100 rounded" alt="banner 3" />
                </div>
            </div>
            <button class="carousel-control-prev" type="button" data-bs-target="#carouselExample" data-bs-slide="prev">
                <span class="carousel-control-prev-icon"></span>
            </button>
            <button class="carousel-control-next" type="button" data-bs-target="#carouselExample" data-bs-slide="next">
                <span class="carousel-control-next-icon"></span>
            </button>
        </div>
    </div>
    
    <div class="container mt-4 mb-4" v-if="activeVouchers.length > 0 && !loading">
        <div class="voucher-header d-flex justify-content-between align-items-center mb-3">
            <h5 class="fw-bold m-0 text-dark"><i class="bi bi-ticket-perforated-fill me-2 text-danger"></i> Voucher & khuyến mãi</h5>
        </div>

        <div class="voucher-carousel-wrapper-outer">
            
            <button class="btn btn-sm carousel-arrow left" @click="scrollVouchers('left')">
                <i class="bi bi-chevron-left"></i>
            </button>

            <div class="voucher-carousel-container" ref="voucherContainerRef">
                <div class="voucher-carousel-wrapper">
                    <div 
                        v-for="voucher in activeVouchers" 
                        :key="voucher.id" 
                        class="voucher-item-card"
                    >
                        <div class="voucher-left">
                            <span class="voucher-type">
                                <i class="bi bi-tag-fill me-1"></i> 
                                {{ voucher.targetComboId || voucher.targetCategoryId ? 'Mục tiêu' : 'Toàn bộ' }}
                            </span>
                        </div>
                        <div class="voucher-center">
                            <h4 class="voucher-discount-text">
                                Giảm {{ voucher.isPercent ? voucher.discountValue + '%' : formatPrice(voucher.discountValue) }}
                            </h4>
                            <p class="voucher-condition">
                                cho đơn hàng
                                <span v-if="voucher.minOrderValue"> trên {{ formatPrice(voucher.minOrderValue) }}</span>
                                <span v-else> bất kỳ</span>
                            </p>
                        </div>
                        <div class="voucher-right">
                            <button class="btn btn-receive" @click="handleReceiveVoucher(voucher.id, voucher.code)">
                                Nhận
                            </button>
                        </div>
                    </div>
                </div>
            </div>
            
            <button class="btn btn-sm carousel-arrow right" @click="scrollVouchers('right')">
                <i class="bi bi-chevron-right"></i>
            </button>
            
        </div>
        
    </div>
    <div class="container menu-bar">
        <div class="d-flex overflow-auto pb-2 mb-3 justify-content-center"> 
            
            <a href="#" 
                class="menu-item search-toggle-button" 
                data-bs-toggle="collapse" 
                data-bs-target="#search-collapse" 
                @click.prevent>
                <i class="bi bi-search"></i> TÌM KIẾM
            </a>
            
            <a v-if="combos.length > 0"
                href="#" 
                class="menu-item"
                :class="{ 'active': activeCategory === 0 }" 
                @click.prevent="selectCategory(0)">
                COMBO
            </a>
            
            <a v-for="group in productsGrouped" 
                :key="group.categoryId"
                href="#" 
                class="menu-item"
                :class="{ 'active': activeCategory === group.categoryId }" 
                @click.prevent="selectCategory(group.categoryId)">
                {{ group.categoryName.toUpperCase() }}
            </a>
        </div>
    </div>

    <div id="search-collapse" class="collapse search-collapse-area">
        <div class="container py-3">
            <div class="input-group input-group-lg shadow-sm">
                <input 
                    type="text" 
                    class="form-control" 
                    placeholder="Tìm kiếm món ăn, combo..." 
                    v-model="searchQuery"
                    @keyup.enter="document.getElementById('search-collapse').classList.remove('show')"
                >
                <button class="btn btn-danger search-btn-collapse" 
                        @click="document.getElementById('search-collapse').classList.remove('show')">
                    <i class="bi bi-search me-1"></i> Tìm kiếm
                </button>
            </div>
        </div>
    </div>
        
    <div class="container mt-3">
        
        <div v-if="loading" class="text-center p-5">
            <div class="spinner-border text-danger" role="status">
                <span class="visually-hidden">Đang tải...</span>
            </div>
            <p class="mt-2">Đang tải sản phẩm...</p>
        </div>
        
        <div v-else-if="apiError" class="alert alert-danger text-center">{{ apiError }}</div>
        
        <div v-else-if="filteredItems.length === 0 && searchQuery" class="alert alert-warning text-center">
            Không tìm thấy kết quả nào cho "{{ searchQuery }}".
        </div>
        <div v-else-if="filteredItems.length === 0" class="alert alert-warning text-center">
            Hiện không có món ăn nào đang hoạt động.
        </div>
        
        <div v-else>
            
            <div v-if="filteredCombos.length > 0" class="mb-5">
                <h3 id="combo-section" data-category-id="0" class="fw-bold mb-3 section-title text-success combo-section-title">
                    COMBO KHUYẾN MÃI
                </h3> 
                
                <div class="row">
                    <div class="col-md-6 mb-4" v-for="combo in filteredCombos" :key="combo.id">
                        <router-link :to="`/product/${combo.id}`" class="text-decoration-none text-dark d-block"> 
                            <div class="card h-100 shadow-sm product-card p-2 cursor-pointer border-success">
                                <div class="row g-0"> 
                                    <div class="col-5"> 
                                        <img :src="combo.imageUrl" class="img-fluid rounded-start" style="height: 100%; object-fit: cover;" :alt="combo.name">
                                    </div>
                                    <div class="col-7"> 
                                        <div class="card-body d-flex flex-column h-100 py-0 ps-3 pe-0">
                                            <h6 class="card-title fw-bold pt-2 mb-1 text-success">{{ combo.name }}</h6>
                                            <div class="product-meta mb-2 d-flex align-items-center text-muted small">
                                                <p class="card-text text-truncate me-2 mb-0">{{ combo.description || 'Combo đặc biệt, giới hạn số lượng.' }}</p>
                                            </div>
                                            <div class="mt-auto pb-2">
                                                <div class="price-container d-flex justify-content-between align-items-center">
                                                    <p class="text-danger fw-bold item-price mb-0">{{ formatPrice(combo.price) }}</p>
                                                   <button 
                                                        class="btn btn-danger select-btn rounded-circle" 
                                                        @click.stop.prevent="addToCartHandler(combo.id)"
                                                    >
                                                        <i class="bi bi-plus-lg"></i>
                                                    </button>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div>
                        </router-link>
                    </div>
                </div>
            </div>
            
            <div v-for="group in filteredProductsGrouped" :key="group.categoryId" class="mb-5">
                
                <h3 :id="`category-${group.categoryId}`" 
                    :data-category-id="group.categoryId"
                    class="fw-bold mb-3 section-title category-section-title">
                    {{ group.categoryName }}
                </h3> 
                
                <div class="row">
                    <div class="col-md-6 mb-4" v-for="item in group.products" :key="item.id">
                        <router-link :to="`/product/${item.id}`" class="text-decoration-none text-dark d-block">
                            <div class="card h-100 shadow-sm product-card p-2 cursor-pointer">
                                <div class="row g-0"> 
                                    <div class="col-5"> 
                                        <img :src="item.imageUrl" class="img-fluid rounded-start" style="height: 100%; object-fit: cover;" :alt="item.name">
                                    </div>
                                    <div class="col-7"> 
                                        <div class="card-body d-flex flex-column h-100 py-0 ps-3 pe-0">
                                            <h6 class="card-title fw-bold pt-2 mb-1">{{ item.name }}</h6>
                                            <div class="product-meta mb-2 d-flex align-items-center text-muted small">
                                                <p class="card-text text-truncate me-2 mb-0">{{ item.description || 'Món ăn đặc biệt.' }}</p>
                                                <i v-if="item.isSpicy" class="bi bi-chilli text-danger ms-auto"></i> 
                                            </div>
                                            <div class="mt-auto pb-2">
                                                <div class="price-container d-flex justify-content-between align-items-center">
                                                    <p class="text-danger fw-bold item-price mb-0">Chỉ từ {{ formatPrice(item.price) }}</p>
                                                    <button 
                                                        class="btn btn-danger select-btn rounded-circle"
                                                        style="top: 10px; right: 10px;"
                                                        @click.stop.prevent="addToCartHandler(item.id)"
                                                    >
                                                        <i class="bi bi-plus-lg"></i>
                                                    </button>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div>
                        </router-link>
                    </div>
                </div>
            </div>
        </div>
    </div>
</div>
</template>

<style>
/* --- 2. CAROUSEL --- */
.carousel-container-center {
    max-width: 1200px;
    margin-left: auto;
    margin-right: auto;
    padding-left: 0;
    padding-right: 0;
}

.carousel-inner,
.carousel-item img {
    border-radius: 12px !important;
}

.carousel-inner img {
    height: 550px;
    object-fit: cover;
}

/* --- 3. MENU BAR (Danh mục - STICKY) --- */
.menu-bar {
    background-color: #ffffff;
    border-bottom: 1px solid #eeeeee;
    padding-top: 5px;
    
    position: sticky; 
    top: 65px; 
    z-index: 999; 
}

.menu-bar .d-flex {
    overflow-x: scroll;
    scroll-snap-type: x mandatory;
    scroll-padding-left: 15px;
    -ms-overflow-style: none;
    scrollbar-width: none;
}

.menu-bar .d-flex::-webkit-scrollbar {
    display: none;
}

/* Menu Item Hover/Active Effects */
.menu-item {
    padding: 10px 15px;
    margin-right: 15px;
    color: #333;
    text-decoration: none;
    font-weight: 600;
    position: relative;
    cursor: pointer;
    flex-shrink: 0;
    scroll-snap-align: start;
    transition: color 0.2s;
}

.menu-item:hover {
    color: #D21B2A; 
}

.menu-item.active {
    color: #D21B2A;
}

.menu-item.active::after {
    content: '';
    position: absolute;
    bottom: -10px;
    left: 0;
    width: 100%;
    height: 3px;
    background-color: #D21B2A;
}

/* Nút TÌM KIẾM trong menu */
.menu-item.search-toggle-button {
    color: #333; 
    transition: color 0.2s;
}

.menu-item.search-toggle-button:hover {
    color: #D21B2A; 
}

/* --- 4. PRODUCT LISTING (Danh sách sản phẩm & Combo) --- */

/* Tiêu đề phần danh mục */
.section-title {
    color: #212529;
    font-size: 1.2rem;
    padding-bottom: 5px;
    border-bottom: 2px solid #D21B2A;
    display: inline-block;
    margin-bottom: 1.5rem !important;
    text-transform: uppercase;
}

.card {
    border: none;
    border-radius: 8px;
    overflow: hidden;
    transition: transform 0.2s ease-out, box-shadow 0.2s ease-out; 
}

.card:hover {
    transform: translateY(-3px);
    box-shadow: 0 4px 15px rgba(0, 0, 0, 0.15) !important;
}

/* Card chính (Container của bố cục 2 cột) */
.product-card {
    padding: 10px !important; 
}

/* Card Body - Nới lỏng chiều cao */
.product-card .card-body {
    min-height: 100px; 
    padding-top: 5px !important;
}

/* Tiêu đề sản phẩm (Cho phép xuống 2 dòng) */
.card-title {
    font-size: 1.5rem;
    line-height: 1.3;
    height: 2.6em; 
    overflow: hidden;
    white-space: normal; 
    display: -webkit-box;
    -webkit-line-clamp: 2; 
    -webkit-box-orient: vertical;
}

/* Mô tả sản phẩm (FIX LỖI TEXT CLIPPING) */
.product-meta p {
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
    max-width: 95%; 
    font-size: 1.1rem;
}

.item-price {
    color: #D21B2A !important;
    font-size: 1.4rem;
    margin-bottom: 0;
}

/* Nút tròn */
.select-btn {
    width: 35px; 
    height: 35px;
    padding: 0;
    line-height: 1; 
    display: flex;
    align-items: center;
    justify-content: center;
    font-size: 1.2rem;
    border-radius: 50% !important; 
    background-color: #D21B2A;
    border-color: #D21B2A;
}

.select-btn:hover {
    background-color: #b31622;
    border-color: #b31622;
}

/* --- 5. VOUCHER CAROUSEL STYLES --- */

/* 🔑 CONTAINER CHỨA VOUCHER VÀ NÚT */
.voucher-carousel-wrapper-outer {
    position: relative;
    display: flex;
    align-items: center;
    padding: 0 30px; /* Thêm padding để tạo không gian cho các nút */
}

/* 🔑 CSS NÚT ĐIỀU HƯỚNG MỚI */
.carousel-arrow {
    position: absolute;
    top: 50%;
    transform: translateY(-50%);
    z-index: 10;
    width: 40px;
    height: 40px;
    border-radius: 50%;
    background-color: #ffffff;
    border: 1px solid #ccc;
    box-shadow: 0 2px 5px rgba(0, 0, 0, 0.1);
    color: #D21B2A;
    display: flex;
    align-items: center;
    justify-content: center;
    opacity: 0.9;
    transition: opacity 0.2s, background-color 0.2s;
}

.carousel-arrow:hover {
    opacity: 1;
    background-color: #f7f7f7;
}

.carousel-arrow.left {
    left: 0;
}

.carousel-arrow.right {
    right: 0;
}


/* Cập nhật container cuộn */
.voucher-carousel-container {
    overflow-x: auto;
    white-space: nowrap;
    padding-bottom: 15px; 
    -ms-overflow-style: none;
    scrollbar-width: none;
    
    /* Cho phép kéo/vuốt */
    -webkit-overflow-scrolling: touch; 
    cursor: grab; 
    user-select: none; 
    
    /* Quan trọng: Đảm bảo cuộn không bị tràn ra ngoài padding của container ngoài */
    width: 100%;
}

.voucher-carousel-container::-webkit-scrollbar {
    display: none;
}

.voucher-carousel-wrapper {
    display: flex;
    gap: 15px;
    scroll-snap-type: x mandatory;
    
    /* Đảm bảo các thẻ voucher nằm trên cùng một dòng và không wrap */
    white-space: nowrap; 
    flex-wrap: nowrap;
}

.voucher-item-card {
    display: flex;
    align-items: center;
    min-width: 300px; 
    height: 90px;
    background: linear-gradient(to right, #ffe6e6 0%, #ffffff 50%); 
    border: 1px solid #ffcccc;
    border-radius: 8px;
    overflow: hidden;
    scroll-snap-align: start;
    box-shadow: 0 2px 5px rgba(0, 0, 0, 0.1);
    flex-shrink: 0; /* Quan trọng: Ngăn thẻ bị co lại */
}

.voucher-left {
    background-color: #ffcccc;
    color: #D21B2A;
    padding: 0 10px;
    height: 100%;
    display: flex;
    align-items: center;
    justify-content: center;
    font-size: 0.9rem;
    font-weight: 600;
    position: relative;
    clip-path: polygon(0 0, 85% 0, 100% 50%, 85% 100%, 0 100%); 
    width: 90px;
}

.voucher-center {
    flex-grow: 1;
    padding-left: 15px;
    text-align: left;
}

.voucher-discount-text {
    font-size: 1.2rem;
    font-weight: 700;
    color: #D21B2A;
    margin-bottom: 0;
}

.voucher-condition {
    font-size: 0.8rem;
    color: #555;
    margin-top: 2px;
    margin-bottom: 0;
}

.voucher-right {
    padding: 0 10px;
}

.btn-receive {
    background-color: #ff4d4f; 
    color: white;
    font-weight: bold;
    border: none;
    padding: 8px 15px;
    border-radius: 6px;
    transition: background-color 0.2s;
    white-space: nowrap;
}

.btn-receive:hover {
    background-color: #d93638;
}

/* Điều chỉnh tiêu đề Voucher */
.voucher-header h5 {
    border-left: 4px solid #D21B2A;
    padding-left: 10px;
}

/* ============================================================= */
/* 🔑 CSS cho khu vực Search Collapse */
/* ============================================================= */
.search-collapse-area {
    background-color: #f8f8f8;
    border-bottom: 1px solid #eee;
    z-index: 998;
    position: relative; 
}

.search-btn-collapse {
    background-color: #D21B2A;
    border-color: #D21B2A;
    font-weight: bold;
    padding: 0 15px;
    white-space: nowrap;
    height: 50px;
    line-height: 50px;
    display: flex;
    align-items: center;
}
.search-btn-collapse:hover {
     background-color: #b31622;
    border-color: #b31622;
}

.input-group-lg .form-control {
    height: 50px;
}
</style>