import { createRouter, createWebHistory } from 'vue-router'
import HomeView from '../views/HomeView.vue'
import LoginView from '../views/Auth/LoginView.vue' // Đã sửa đường dẫn Auth
import RegisterView from '../views/Auth/RegisterView.vue' // Đã sửa đường dẫn Auth
import CartView from '../views/CartView.vue'

// Client Views
import ProductDetailView from '../views/ProductDetailView.vue' 
import UserProfileView from '../views/UserProfileView.vue' 
import UserOrderView from '../views/UserOrderView.vue' 
import UserOrderDetailView from '../views/UserOrderDetailView.vue' 
import SelectVoucher from '../views/SelectVoucher.vue'

// Admin Views (Giả định AdminDashboardView là Layout Component chứa Sidebar và RouterView)
import AdminDashboardView from '../views/Admin/AdminDashboardView.vue' 
import AdminProductView from '../views/Admin/AdminProductView.vue' 
import AdminUserView from '../views/Admin/AdminUserView.vue' 
import AdminProductCreateView from '../views/Admin/AdminProductCreateView.vue'
import AdminProductEditView from '../views/Admin/AdminProductEditView.vue' 
import AdminUserCreateView from '../views/Admin/AdminUserCreateView.vue'
import AdminUserEditView from '../views/Admin/AdminUserEditView.vue'
import AdminReviewView from '../views/Admin/AdminReviewView.vue'
import AdminComboView from '../views/Admin/AdminComboView.vue'
import AdminComboCreateView from '../views/Admin/AdminComboCreateView.vue'
import AdminComboEditView from '../views/Admin/AdminComboEditView.vue'
import AdminCategoryView from '../views/Admin/AdminCategoryView.vue'
import AdminOrderView from '../views/Admin/AdminOrderView.vue' 
import AdminVoucherView from '../views/Admin/AdminVoucherView.vue'

import { authGetters } from '@/stores/auth'; 

const router = createRouter({
    history: createWebHistory(import.meta.env.BASE_URL),
    routes: [
        { path: '/', name: 'home', component: HomeView },
        { path: '/login', name: 'login', component: LoginView },
        { path: '/register', name: 'register', component: RegisterView },
        { path: '/cart', name: 'cart', component: CartView },
        { 
            path: '/cart/select-voucher', 
            name: 'select-voucher', 
            component: SelectVoucher, 
            meta: { requiresAuth: true } 
        },
        { 
            path: '/product/:id', 
            name: 'product-detail', 
            component: ProductDetailView 
        },

        // --- CẤU TRÚC ROUTE PROFILE (OK) ---
        {
            path: '/profile',
            meta: { requiresAuth: true },
            children: [
                // Tự động chuyển hướng từ /profile sang /profile/info
                { path: '', redirect: { name: 'user-info' } }, 
                
                { 
                    path: 'info', 
                    name: 'user-info', 
                    component: UserProfileView 
                },
                { 
                    path: 'orders', 
                    name: 'user-orders', 
                    component: UserOrderView 
                },
                { 
                    path: 'orders/:id', 
                    name: 'user-order-details', 
                    component: UserOrderDetailView 
                }
            ]
        },
                    
        // --- CẤU TRÚC ROUTE ADMIN (ĐÃ SỬA) ---
        // Giả định AdminDashboardView.vue là Layout Component (có Sidebar và <router-view>)
        {
            path: '/admin',
            component: AdminDashboardView, 
            meta: { requiresAuth: true, roles: ['Admin'] },
            children: [
                // Thêm một route con để hiển thị Dashboard khi truy cập /admin
                { 
                    path: '', 
                    name: 'admin-dashboard', 
                    component: AdminProductView // Giả định màn hình mặc định sau khi đăng nhập là Products
                },
                
                // Routes Users
                { path: 'users', name: 'admin-users', component: AdminUserView }, 
                { path: 'users/create', name: 'admin-users-create', component: AdminUserCreateView },
                { path: 'users/edit/:id', name: 'admin-users-edit', component: AdminUserEditView },

                // Routes Products
                { path: 'products', name: 'admin-products', component: AdminProductView }, 
                { path: 'products/create', name: 'admin-products-create', component: AdminProductCreateView },
                { path: 'products/edit/:id', name: 'admin-products-edit', component: AdminProductEditView },
                
                // Routes Categories
                { path: 'categories', name: 'admin-categories', component: AdminCategoryView },

                // Routes Combos
                { path: 'combos', name: 'admin-combos', component: AdminComboView },
                { path: 'combos/create', name: 'admin-combos-create', component: AdminComboCreateView },
                { path: 'combos/edit/:id', name: 'admin-combos-edit', component: AdminComboEditView },

                // Các routes còn lại
                { path: 'reviews', name: 'admin-reviews', component: AdminReviewView },
                { path: 'orders', name: 'admin-orders', component: AdminOrderView },
                { path: 'vouchers', name: 'admin-vouchers', component: AdminVoucherView },
            ]
        },
        // Thêm route 404 Catch-all (Tùy chọn)
        { 
            path: '/:pathMatch(.*)*', 
            name: 'NotFound', 
            component: { template: '<div class="text-center p-5"><h1>404</h1><p>Không tìm thấy trang.</p><router-link to="/">Về trang chủ</router-link></div>' } 
        }
    ],
});

// NAVIGATION GUARD
router.beforeEach((to, from, next) => {
    const isAuthenticated = authGetters.isAuthenticated.value;
    const userRole = authGetters.userRole.value;
    const requiredRoles = to.meta.roles;

    if (to.meta.requiresAuth) {
        if (!isAuthenticated) {
            // Chuyển hướng đến trang đăng nhập nếu chưa đăng nhập
            return next('/login');
        }
        
        if (requiredRoles && !requiredRoles.includes(userRole)) {
            // Chuyển hướng đến trang chủ nếu không có quyền
            alert('Bạn không có quyền truy cập trang này.');
            return next('/');
        }
    }
    next();
});

export default router;