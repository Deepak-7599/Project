// 1. Mobile menu: open and close
const menuBtn = document.querySelector(".menu-btn");
const navLinks = document.querySelector(".nav-links");

menuBtn.addEventListener("click", () => {
  const isOpen = navLinks.classList.toggle("open");
  menuBtn.setAttribute("aria-expanded", isOpen);
});

// Close the menu after a link is clicked
navLinks.addEventListener("click", (event) => {
  if (event.target.tagName === "A") {
    navLinks.classList.remove("open");
    menuBtn.setAttribute("aria-expanded", "false");
  }
});

// 2. Fade in sections while scrolling
const items = document.querySelectorAll(".reveal");
const observer = new IntersectionObserver((entries) => {
  entries.forEach((entry) => {
    if (entry.isIntersecting) {
      entry.target.classList.remove("hidden");
      observer.unobserve(entry.target);
    }
  });
}, { threshold: 0.15 });

items.forEach((item) => {
  item.classList.add("hidden");
  observer.observe(item);
});

// 3. Contact form (demo only: it does not send anything yet)
const form = document.getElementById("contactForm");
const formStatus = document.getElementById("formStatus");

form.addEventListener("submit", (event) => {
  event.preventDefault();
  const name = document.getElementById("name").value.trim();
  formStatus.textContent = `Thank you, ${name}! (Demo: your message was not sent.)`;
  form.reset();
});

// 4. Show the current year in the footer
document.getElementById("year").textContent = new Date().getFullYear();
