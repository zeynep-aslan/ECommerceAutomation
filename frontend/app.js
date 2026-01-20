const API_BASE = 'http://localhost:5000';
let currentUser = null;
let cart = [];

async function checkHealth() {
    const services = [
        { name: 'Identity', path: '/health/identity' },
        { name: 'Catalog', path: '/health/catalog' },
        { name: 'Cart', path: '/health/cart' },
        { name: 'Order', path: '/health/order' },
        { name: 'Inventory', path: '/health/inventory' },
        { name: 'Payment', path: '/health/payment' },
        { name: 'Notification', path: '/health/notification' }
    ];

    const healthStatus = document.getElementById('healthStatus');
    healthStatus.innerHTML = '';

    for (const service of services) {
        try {
            const response = await fetch(`${API_BASE}${service.path}`);
            const data = await response.json();
            const isHealthy = data.status === 'Healthy';
            
            healthStatus.innerHTML += `
                <div class="health-item ${isHealthy ? 'healthy' : 'unhealthy'}">
                    ${service.name}<br>${isHealthy ? '✅' : '❌'}
                </div>
            `;
        } catch (error) {
            healthStatus.innerHTML += `
                <div class="health-item unhealthy">
                    ${service.name}<br>❌
                </div>
            `;
        }
    }
}

function showSection(sectionName, el = null) {
    document.querySelectorAll('.section').forEach(s => s.classList.remove('active'));
    document.querySelectorAll('.tab').forEach(t => t.classList.remove('active'));

    document.getElementById(`${sectionName}Section`).classList.add('active');

    // el geldiyse onu aktif yap, gelmediyse ilgili tab'ı bul
    if (el) {
        el.classList.add('active');
    } else {
        const tab = document.querySelector(`.tab[onclick*="showSection('${sectionName}'"]`);
        if (tab) tab.classList.add('active');
    }

    if (sectionName === 'products') loadProducts();
    else if (sectionName === 'cart') loadCart();
    else if (sectionName === 'orders') loadOrders();
}

function showMessage(elementId, message, isError = false) {
    const element = document.getElementById(elementId);
    element.innerHTML = `<div class="message ${isError ? 'error' : 'success'}">${message}</div>`;
    setTimeout(() => {
        element.innerHTML = '';
    }, 3000);
}

function updateUserInfo() {
    const userInfo = document.getElementById('userInfo');
    const authForms = document.getElementById('authForms');
    
    if (currentUser) {
        userInfo.style.display = 'block';
        authForms.style.display = 'none';
        userInfo.innerHTML = `
            <div class="user-info">
                <div>
                    <strong>Welcome, ${currentUser.fullName}</strong><br>
                    <small>${currentUser.email}</small>
                </div>
                <button onclick="logout()">Logout</button>
            </div>
        `;
    } else {
        userInfo.style.display = 'none';
        authForms.style.display = 'grid';
    }
}

document.getElementById('registerForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    
    const data = {
        fullName: document.getElementById('regFullName').value,
        email: document.getElementById('regEmail').value,
        password: document.getElementById('regPassword').value
    };

    try {
        const response = await fetch(`${API_BASE}/api/auth/register`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });

        if (response.ok) {
            const result = await response.json();
            currentUser = result;
            localStorage.setItem('user', JSON.stringify(result));
            showMessage('authMessage', 'Registration successful!');
            updateUserInfo();
            document.getElementById('registerForm').reset();
        } else {
            showMessage('authMessage', 'Registration failed!', true);
        }
    } catch (error) {
        showMessage('authMessage', 'Error: ' + error.message, true);
    }
});

document.getElementById('loginForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    
    const data = {
        email: document.getElementById('loginEmail').value,
        password: document.getElementById('loginPassword').value
    };

    try {
        const response = await fetch(`${API_BASE}/api/auth/login`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });

        if (response.ok) {
            const result = await response.json();
            currentUser = result;
            localStorage.setItem('user', JSON.stringify(result));
            showMessage('authMessage', 'Login successful!');
            updateUserInfo();
            document.getElementById('loginForm').reset();
        } else {
            showMessage('authMessage', 'Invalid credentials!', true);
        }
    } catch (error) {
        showMessage('authMessage', 'Error: ' + error.message, true);
    }
});

function logout() {
    currentUser = null;
    localStorage.removeItem('user');
    updateUserInfo();
    showMessage('authMessage', 'Logged out successfully!');
}

async function loadProducts() {
    const grid = document.getElementById('productsGrid');
    grid.innerHTML = '<div class="loading">Loading products...</div>';

    try {
        const [productsResp, invResp] = await Promise.all([
            fetch(`${API_BASE}/api/products`),
            fetch(`${API_BASE}/api/inventory`)
        ]);

        const products = await productsResp.json();
        const inventory = await invResp.json();

        const invMap = new Map(inventory.map(x => [x.productId, x]));

        grid.innerHTML = products.map(product => {
            const inv = invMap.get(product.id);
            const stockToShow = inv ? inv.availableQuantity : product.stockQuantity;

            return `
        <div class="product-card">
          <img src="${product.imageUrl}" alt="${product.name}">
          <div class="product-name">${product.name}</div>
          <div>${product.description}</div>
          <div class="product-price">$${product.price.toFixed(2)}</div>
          <div style="font-size: 12px; color: #666; margin-bottom: 10px;">
            Stock: ${stockToShow}
          </div>
          <button onclick="addToCart('${product.id}', '${product.name}', ${product.price})" ${!currentUser ? 'disabled' : ''}>
            ${currentUser ? 'Add to Cart' : 'Login to Buy'}
          </button>
        </div>
      `;
        }).join('');
    } catch (error) {
        grid.innerHTML = '<div class="message error">Error loading products!</div>';
    }
}

async function addToCart(productId, productName, price) {
    if (!currentUser) {
        alert('Please login first!');
        return;
    }

    try {
        const response = await fetch(`${API_BASE}/api/cart/${currentUser.userId}/items`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                productId,
                productName,
                unitPrice: price,
                quantity: 1
            })
        });

        if (response.ok) {
            alert('Added to cart!');
        } else {
            const text = await response.text().catch(() => '');
            alert(`Error adding to cart! (${response.status}) ${text}`);
        }
    } catch (error) {
        alert('Error adding to cart!');
    }
}

async function loadCart() {
    const cartItems = document.getElementById('cartItems');
    const cartTotal = document.getElementById('cartTotal');
    const checkoutBtn = document.getElementById('checkoutBtn');

    if (!currentUser) {
        cartItems.innerHTML = '<div class="message">Please login to view cart.</div>';
        checkoutBtn.disabled = true;
        return;
    }

    cartItems.innerHTML = '<div class="loading">Loading cart...</div>';

    try {
        const response = await fetch(`${API_BASE}/api/cart/${currentUser.userId}`);
        const cartData = await response.json();

        if (!cartData.items || cartData.items.length === 0) {
            cartItems.innerHTML = '<div class="message">Your cart is empty.</div>';
            cartTotal.innerHTML = '';
            checkoutBtn.disabled = true;
            return;
        }

        cart = cartData.items;
        cartItems.innerHTML = cart.map(item => `
            <div class="cart-item">
                <div>
                    <strong>${item.productName}</strong><br>
                    <small>$${item.unitPrice.toFixed(2)} x ${item.quantity}</small>
                </div>
                <div>
                    <strong>$${item.subtotal.toFixed(2)}</strong>
                    <button onclick="removeFromCart('${item.id}')" style="margin-left: 10px; background: #dc3545;">Remove</button>
                </div>
            </div>
        `).join('');

        cartTotal.innerHTML = `Total: $${cartData.totalAmount.toFixed(2)}`;
        checkoutBtn.disabled = false;
    } catch (error) {
        cartItems.innerHTML = '<div class="message error">Error loading cart!</div>';
    }
}

async function removeFromCart(itemId) {
    try {
        const response = await fetch(`${API_BASE}/api/cart/${currentUser.userId}/items/${itemId}`, {
            method: 'DELETE'
        });

        if (response.ok) {
            loadCart();
        }
    } catch (error) {
        alert('Error removing item!');
    }
}

async function checkout() {
    if (!currentUser || cart.length === 0) return;

    const orderData = {
        userId: currentUser.userId,
        items: cart.map(item => ({
            productId: item.productId,
            productName: item.productName,
            unitPrice: item.unitPrice,
            quantity: item.quantity
        }))
    };

    let result;

    try {
        const response = await fetch(`${API_BASE}/api/orders`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(orderData)
        });

        if (!response.ok) {
            // Order gerçekten başarısızsa burada hata göster
            const text = await response.text().catch(() => '');
            alert(`Error creating order! (${response.status}) ${text}`);
            return;
        }

        result = await response.json();

    } catch (error) {
        alert('Error creating order! ' + error.message);
        return;
    }

    // ✅ Buradan sonrası "post-actions": hata olsa bile order success kalmalı
    try {
        const delResp = await fetch(`${API_BASE}/api/cart/${currentUser.userId}`, { method: 'DELETE' });
        if (!delResp.ok) {
            console.warn('Cart cleanup failed:', delResp.status);
            // İstersen kullanıcıya ufak uyarı:
            // alert('Order created, but cart cleanup failed.');
        }
    } catch (e) {
        console.warn('Cart cleanup network error:', e);
    }

    alert(`Order created successfully! Order ID: ${result.orderId}`);

    // Sekmeye düzgün geçiş (aşağıdaki showSection fix'iyle birlikte)
    showSection('orders');
    loadOrders();
    // İstersen cart UI'ını da sıfırla:
    cart = [];
}


async function loadOrders() {
    const ordersList = document.getElementById('ordersList');

    if (!currentUser) {
        ordersList.innerHTML = '<div class="message">Please login to view orders.</div>';
        return;
    }

    ordersList.innerHTML = '<div class="loading">Loading orders...</div>';

    try {
        const response = await fetch(`${API_BASE}/api/orders/user/${currentUser.userId}`);
        const orders = await response.json();

        if (orders.length === 0) {
            ordersList.innerHTML = '<div class="message">No orders yet.</div>';
            return;
        }

        ordersList.innerHTML = orders.map(order => `
            <div class="order-card">
                <div style="display: flex; justify-content: space-between; margin-bottom: 10px;">
                    <div>
                        <strong>Order #${order.id.substring(0, 8)}</strong><br>
                        <small>${new Date(order.createdAt).toLocaleString()}</small>
                    </div>
                    <span class="order-status ${order.status.toLowerCase()}">${order.status}</span>
                </div>
                <div>
                    ${order.items.map(item => `
                        <div style="padding: 5px 0; border-bottom: 1px solid #eee;">
                            ${item.productName} x ${item.quantity} = $${item.subtotal.toFixed(2)}
                        </div>
                    `).join('')}
                </div>
                <div style="text-align: right; margin-top: 10px; font-size: 18px; font-weight: bold;">
                    Total: $${order.totalAmount.toFixed(2)}
                </div>
            </div>
        `).join('');
    } catch (error) {
        ordersList.innerHTML = '<div class="message error">Error loading orders!</div>';
    }
}

window.onload = () => {
    const savedUser = localStorage.getItem('user');
    if (savedUser) {
        currentUser = JSON.parse(savedUser);
        updateUserInfo();
    }
    checkHealth();
    setInterval(checkHealth, 30000);
};
