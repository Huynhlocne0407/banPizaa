<script setup>
import { authGetters } from '@/stores/auth';
import { computed } from 'vue';

const auth = authGetters;
const isAdmin = computed(() => auth.userRole.value === 'Admin');
const userName = auth.userName;

const displayName = computed(() => userName.value || 'Quản trị viên');
</script>

<template>
    <div class="container-fluid mt-5 admin-page-container">
        
        <div v-if="isAdmin">
            <h2 class="fw-bold text-danger mb-3 ms-3">BẢNG ĐIỀU KHIỂN QUẢN TRỊ VIÊN</h2>
            
            <div class="row">
                
                <div class="col-md-2">
                    <div class="list-group admin-sidebar shadow-sm rounded mb-4">
                        <p class="list-group-item bg-white text-muted fw-bold mb-3 border rounded p-2">
                            <i class="bi bi-person-circle me-2"></i> Xin chào {{ displayName }}
                        </p>

                        <router-link to="/admin/users" class="list-group-item list-group-item-action">
                            <i class="bi bi-people-fill me-2"></i> Quản lí người dùng
                        </router-link>
                        
                        <router-link to="/admin/products" class="list-group-item list-group-item-action">
                            <i class="bi bi-box-seam me-2"></i> Quản lí sản phẩm
                        </router-link>

                        <router-link :to="{ name: 'admin-categories' }" class="list-group-item list-group-item-action">
                            <i class="bi bi-tag-fill me-2"></i> Quản lí Loại món ăn
                        </router-link>

                        <router-link :to="{ name: 'admin-combos' }" class="list-group-item list-group-item-action">
                            <i class="bi bi-gift-fill me-2"></i> Quản lí Combo sản phẩm
                        </router-link>

                        <router-link :to="{ name: 'admin-reviews' }" class="list-group-item list-group-item-action">
                            <i class="bi bi-chat-left-text me-2"></i> Quản lí đánh giá sản phẩm
                        </router-link>
                        
                        <router-link :to="{ name: 'admin-vouchers' }" class="list-group-item list-group-item-action">
                            <i class="bi bi-ticket-fill me-2"></i> Quản lí Voucher
                        </router-link>

                        <router-link :to="{ name: 'admin-orders' }" class="list-group-item list-group-item-action">
                            <i class="bi bi-bar-chart-line-fill me-2"></i> Quản lí Đơn hàng
                        </router-link>
                        
                        <router-link to="/" class="list-group-item list-group-item-action text-danger mt-3 border-top">
                            <i class="bi bi-house-door-fill me-2"></i> Trở về Trang chủ
                        </router-link>
                    </div>
                </div>

                <div class="col-md-10 admin-content-area">
                    <router-view></router-view>
                </div>
            </div>

        </div> 
        <div v-else class="alert alert-danger text-center">
            Bạn không có quyền truy cập trang này.
        </div>
    </div>
</template>

<style scoped>
/* Thêm CSS cho menu Active */
.admin-sidebar .list-group-item-action.router-link-active {
    background-color: #f8d7da;
    border-left: 5px solid #D21B2A; 
    font-weight: bold;
    color: #D21B2A;
}
.list-group {
    border-radius: 8px;
    overflow: hidden;
}
</style>