import 'bootstrap/dist/css/bootstrap.min.css'
import 'bootstrap/dist/js/bootstrap.bundle.min.js' 
import 'bootstrap-icons/font/bootstrap-icons.css';
import { createApp } from 'vue'
import { createPinia } from 'pinia'
import App from './App.vue'
import router from './router'
import GoogleLoginPlugin from 'vue3-google-login'
import './assets/main.css'
// CẤU TRÚC HIỆN TẠI ĐÃ ĐÚNG:
const pinia = createPinia() // 1. Tạo Pinia

const app = createApp(App)
app.use(GoogleLoginPlugin,{
    clientId:'85996185284-359u02mhbabao61k9dkvqr51m9h1a5rk.apps.googleusercontent.com'
})

  // 2. Tạo App
app.use(pinia)               // 3. Dùng Pinia
app.use(router)              // 4. Dùng Router
app.mount('#app')            // 5. Mount App