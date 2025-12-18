<script setup>
import { computed } from 'vue';
import { useRouter, useRoute, RouterLink, RouterView } from 'vue-router';
import { authGetters, authActions } from '@/stores/auth';
import { useCartStore } from '@/stores/cart';

const router = useRouter();
const route = useRoute();
const cartStore = useCartStore();

const isAuthenticated = authGetters.isAuthenticated;
const userRole = authGetters.userRole;
const userName = computed(() => authGetters.user.value?.fullName || authGetters.user.value?.email);

// Số lượng giỏ hàng
const cartCount = computed(() => cartStore.cartData?.cartDetails?.reduce((s, i) => s + i.quantity, 0) || 0);

// Lấy tên rút gọn cho dropdown
const displayName = computed(() => {
    const name = authGetters.user.value?.fullName || authGetters.user.value?.email;
    return name ? name.split(' ')[0] : 'Tài khoản';
});

// Logout
const handleLogout = () => {
    authActions.setLogout();
    router.push({ name: 'home' });
};
</script>

<template>
<nav class="navbar navbar-light bg-white border-bottom fixed-top custom-navbar">
  <div class="container-fluid container-custom">
      <RouterLink to="/" class="navbar-brand logo-link d-flex align-items-center">
        <img src="/Img/logone1.png" alt="Logo" class="header-logo ">
      </RouterLink>


    <div class="d-flex align-items-center header-actions">

      <!-- Giỏ hàng pill -->
      <RouterLink to="/cart" class="text-decoration-none me-3">
        <div class="icon-pill d-flex align-items-center">
          <span class="cart-count-inline me-2">{{ cartCount }}</span>
          <i class="bi bi-cart-fill fs-5"></i>
        </div>
      </RouterLink>

      <!-- Dropdown người dùng -->
      <div v-if="isAuthenticated" class="dropdown">
        <div class="icon-pill cursor-pointer dropdown-toggle no-caret d-flex align-items-center"
             role="button" id="profileDropdown" data-bs-toggle="dropdown" aria-expanded="false">
          <i class="bi bi-person-fill fs-5"></i>
          <i class="bi bi-caret-down-fill arrow-icon-blue ms-1"></i>
        </div>

        <ul class="dropdown-menu dropdown-menu-end shadow-sm border-0 mt-2" aria-labelledby="profileDropdown">
          <li class="px-3 py-2 border-bottom">
            <div class="fw-bold text-dark">{{ displayName }}</div>
            <div class="small text-muted">{{ authGetters.user.value?.email }}</div>
          </li>
          <li v-if="userRole === 'Admin'">
            <RouterLink :to="{ name: 'admin-users' }" class="dropdown-item text-danger">
              <i class="bi bi-speedometer2 me-2"></i> Quản lý
            </RouterLink>
          </li>
          <li>
            <RouterLink to="/profile/info" class="dropdown-item">
              <i class="bi bi-person-vcard me-2"></i> Hồ sơ cá nhân
            </RouterLink>
          </li>
          <li>
            <RouterLink to="/profile/orders" class="dropdown-item">
              <i class="bi bi-bag me-2"></i> Đơn hàng của tôi
            </RouterLink>
          </li>
          <li><hr class="dropdown-divider"></li>
          <li>
            <a class="dropdown-item text-danger" href="#" @click.prevent="handleLogout">
              <i class="bi bi-box-arrow-right me-2"></i> Đăng xuất
            </a>
          </li>
        </ul>
      </div>

      <!-- Nếu chưa đăng nhập -->
      <RouterLink v-else to="/login" class="btn btn-sm btn-outline-danger ms-2">
        Đăng nhập
      </RouterLink>

    </div>
  </div>
</nav>

<div style="height: 70px;"></div>

<RouterView />


<footer class="pizza-hut-footer">
    <div class="footer-container">

        <div class="footer-column logo-social">
            <div class="logo">
                <a href="/"> 
                    <img src="/Img/logone222.png" alt="Pizza ">
                </a>
            </div>
            <div class="social-icons">
                <a href="" class="icon facebook">
                    <img src="/Img/logoFb.png" alt="Facebook">
                </a>
                <a href="" class="icon youtube">
                    <img src="/Img/logoytb.png" alt="YouTube">
                </a>
                <a href="" class="icon gmail">
                    <img src="/Img/LogoGmail.png" alt="Gmail">
                </a>
            </div>
        </div>

        <div class="footer-column about-us">
            <h3>Về chúng tôi</h3>
            <ul>
                <li><a href="#">Giới thiệu</a></li>
                <li><a href="#">Tầm nhìn và sứ mệnh của chúng tôi</a></li>
                <li><a href="#">Giá trị cốt lõi</a></li>
                <li><a href="#">An toàn thực phẩm</a></li>
                <li><a href="#">LIMO</a></li>
                <li><a href="#">Cơ hội nghề nghiệp</a></li>
            </ul>
        </div>

        <div class="footer-column store-locations">
            <h3>Vị trí cửa hàng</h3>
            <ul>
                <li><a href="#">Miền Bắc</a></li>
                <li><a href="#">Miền Trung</a></li>
                <li><a href="#">Miền Nam</a></li>
            </ul>
        </div>

    </div>
</footer>


</template>

<style scoped>
.custom-navbar {
  height: 70px;
  z-index: 1050;
  background-color: #fff !important;
}

.container-custom {
  padding-left: 0 !important;
  padding-right: 0 !important;
}

.navbar-brand { padding: 0; }
.header-logo { height: 50px; object-fit: contain; }

.icon-pill {
  height: 48px;
  border: 1px solid #e0e0e0;
  border-radius: 50px;
  padding: 0 15px;
  display: flex;
  align-items: center;
  background-color: #fff;
  transition: all 0.2s ease-in-out;
  color: #333;
}

.icon-pill:hover {
  border-color: #D21B2A;
  color: #D21B2A;
  background-color: #fff5f5;
  box-shadow: 0 2px 8px rgba(210, 27, 42, 0.15);
}

.icon-pill i { font-size: 1.3rem; }

.cart-count-inline {
  font-weight: bold;
  font-size: 1rem;
  color: #333;
}

.arrow-icon-blue {
  font-size: 0.7rem !important;
  color: #007bff;
  margin-left: 4px;
  margin-top: 2px;
}

.no-caret::after { display: none; }
.cursor-pointer { cursor: pointer; }

.dropdown-menu {
  border-radius: 8px;
  min-width: 200px;
}

/* Đảm bảo rằng bạn đã bao gồm các tệp ảnh logo, icon mạng xã hội, và nút tải ứng dụng */

.pizza-hut-footer {
    background-color: #f7f7f7; /* Màu nền xám nhạt */
    padding: 30px 0;
    font-family: Arial, sans-serif; /* Font cơ bản */
}

.footer-container {
    max-width: 1200px; /* Chiều rộng tối đa của nội dung */
    margin: 0 auto;
    padding: 0 20px;
    display: flex; /* Sử dụng Flexbox để căn chỉnh các cột */
    justify-content: space-between;
    gap: 30px; /* Khoảng cách giữa các cột */
}

.footer-column {
    flex-grow: 1;
    min-width: 150px; /* Chiều rộng tối thiểu cho các cột nội dung */
}

/* --- Định kiểu cột Logo/Social --- */
.logo-social {
    flex-basis: 25%; /* Cột đầu tiên có thể rộng hơn một chút */
    min-width: 200px;
}

.logo img {
    max-width: 200px; /* Điều chỉnh kích thước logo */
    height: auto;
    display: block;
    margin-bottom: 15px;
}

.social-icons {
    display: flex;
    gap: 10px;
}

.social-icons .icon img {
    width: 30px; /* Kích thước icon mạng xã hội */
    height: 30px;
}
/* Lưu ý: Trong hình ảnh, các icon là màu đỏ/xanh, bạn sẽ cần các tệp ảnh icon phù hợp. */

/* --- Định kiểu các cột liên kết --- */
.footer-column h3 {
    font-size: 16px;
    font-weight: bold;
    color: #333;
    margin-bottom: 20px;
}

.footer-column ul {
    list-style: none;
    padding: 0;
    margin: 0;
}

.footer-column ul li {
    margin-bottom: 10px;
}

.footer-column ul li a {
    text-decoration: none;
    color: #666; /* Màu chữ liên kết */
    font-size: 16px; /* Tăng kích thước chữ liên kết */
    transition: color 0.2s;
}

.footer-column ul li a:hover {
    color: #000; /* Thay đổi màu khi di chuột */
}

/* --- Định kiểu cột Tải ứng dụng --- */


</style>
