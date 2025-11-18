// ADDED: Default JavaScript for browser pages
(function() {
    'use strict';

// ULTRA VIBE: Initialize AI-powered page
document.addEventListener('DOMContentLoaded', function() {
    console.log('🤖 CoresBrowser AI Ultra page loaded');
    initializeUltraPage();
});

function initializeUltraPage() {
    // ULTRA VIBE: AI-powered click handlers
    const linkCards = document.querySelectorAll('.link-card');
    linkCards.forEach((card, index) => {
        card.addEventListener('click', function(e) {
            const url = this.getAttribute('href');
            if (url && url.startsWith('http')) {
                console.log('🚀 AI Navigation to:', url);

                // ULTRA VIBE: Add loading animation
                this.style.transform = 'scale(0.95)';
                setTimeout(() => {
                    this.style.transform = 'scale(1)';
                }, 150);

                // Navigation will be handled by the browser
            }
        });

        // ULTRA VIBE: Add hover sound effect (visual feedback)
        card.addEventListener('mouseenter', function() {
            this.style.boxShadow = '0 20px 50px rgba(0, 212, 255, 0.4), 0 0 30px rgba(157, 78, 221, 0.3)';
        });

        card.addEventListener('mouseleave', function() {
            this.style.boxShadow = '';
        });
    });

    // ULTRA VIBE: Advanced AI animations
    animateUltraElements();

    // ULTRA VIBE: AI status updates
    updateAIStatus();
}

// ULTRA VIBE: Advanced animation system
function animateUltraElements() {
    const cards = document.querySelectorAll('.link-card');
    const features = document.querySelectorAll('.feature-item');

    // ULTRA VIBE: Staggered card animations
    cards.forEach((card, index) => {
        card.style.opacity = '0';
        card.style.transform = 'translateY(30px) rotateX(10deg)';

        setTimeout(() => {
            card.style.transition = 'all 0.8s cubic-bezier(0.175, 0.885, 0.32, 1.275)';
            card.style.opacity = '1';
            card.style.transform = 'translateY(0) rotateX(0deg)';
        }, index * 150);
    });

    // ULTRA VIBE: Feature animations
    features.forEach((feature, index) => {
        feature.style.opacity = '0';
        feature.style.transform = 'translateX(-20px)';

        setTimeout(() => {
            feature.style.transition = 'all 0.6s ease-out';
            feature.style.opacity = '1';
            feature.style.transform = 'translateX(0)';
        }, 1000 + index * 200);
    });

    // ULTRA VIBE: Title glow animation
    const title = document.querySelector('h1');
    if (title) {
        setTimeout(() => {
            title.style.animation = 'glow 2s ease-in-out infinite alternate';
        }, 500);
    }
}

// ULTRA VIBE: AI status monitoring
function updateAIStatus() {
    const statusElement = document.querySelector('.ai-status');
    if (statusElement) {
        const messages = [
            'AI Systems Online',
            'Neural Networks Active',
            'Security Protocols Engaged',
            'Ultra Mode Activated'
        ];

        let messageIndex = 0;
        setInterval(() => {
            const span = statusElement.querySelector('span:last-child');
            if (span) {
                span.style.opacity = '0';
                setTimeout(() => {
                    span.textContent = messages[messageIndex];
                    span.style.opacity = '1';
                    messageIndex = (messageIndex + 1) % messages.length;
                }, 300);
            }
        }, 3000);
    }
}

// ULTRA VIBE: Browser API integration with AI
if (typeof browserClient !== 'undefined') {
    browserClient.initialize().then(connected => {
        if (connected) {
            console.log('🤖 AI Browser client connected - Ultra mode engaged');

            // ULTRA VIBE: Send AI status to browser
            if (window.CoresBrowser) {
                window.CoresBrowser.logNavigation('ai-homepage-loaded');
            }
        } else {
            console.warn('⚠️ AI Browser connection failed - Fallback mode activated');
        }
    });
} else {
    console.log('🚀 Ultra page loaded - AI client not available');
}
})();

